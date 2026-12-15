using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Files;

/// <summary>
/// Covers the library (spec 2026-12-15-library, L1): uploads with thumbnails and fingerprints, folders,
/// tags, the list's filters, the port other modules call (module folders), the delete refused while in
/// use, and another user's files staying out of reach.
/// </summary>
[Collection("Integration")]
public sealed class LibraryTests : IAsyncLifetime
{
    private const string Url = "/api/v1/files/library";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public LibraryTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Requires_authentication() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync(Url)).StatusCode);

    [Fact]
    public async Task A_large_image_gets_a_thumbnail_and_its_bytes_come_back_as_sent()
    {
        await AuthAsync("lib1");
        var png = Png(800, 600);

        var file = await UploadAsync(png, "Beach.PNG", "image/png");

        Assert.Equal(("Beach.PNG", "png", "image"), (file.Name, file.Extension, file.Category));
        Assert.Equal((800, 600, true), (file.Width, file.Height, file.HasThumbnail));
        Assert.Null(file.FolderId);

        var original = await _client.GetAsync($"{Url}/{file.Id}/content");
        Assert.Equal(png, await original.Content.ReadAsByteArrayAsync());

        var thumbnail = await _client.GetAsync($"{Url}/{file.Id}/thumbnail");
        using var decoded = Image.Load(await thumbnail.Content.ReadAsByteArrayAsync());
        Assert.Equal((400, 300), (decoded.Width, decoded.Height));
    }

    [Fact]
    public async Task A_small_image_is_its_own_thumbnail_and_a_pdf_has_none()
    {
        await AuthAsync("lib2");
        var png = Png(120, 40);

        var icon = await UploadAsync(png, "icon.png", "image/png");
        var pdf = await UploadAsync(Encoding.UTF8.GetBytes("%PDF-1.7"), "receipt.pdf", "application/pdf");

        Assert.Equal(png, await _client.GetByteArrayAsync($"{Url}/{icon.Id}/thumbnail"));
        Assert.Equal(("document", false), (pdf.Category, pdf.HasThumbnail));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{pdf.Id}/thumbnail")).StatusCode);
    }

    [Fact]
    public async Task An_empty_file_is_refused()
    {
        await AuthAsync("lib3");
        Assert.Equal(HttpStatusCode.BadRequest, (await PostFileAsync([], "empty.txt", "text/plain")).StatusCode);
    }

    [Fact]
    public async Task Files_are_listed_by_folder_name_category_and_tags()
    {
        await AuthAsync("lib4");
        var trips = await CreateFolderAsync("Trips");
        var beach = await UploadAsync(Png(10, 10), "beach.png", "image/png", trips.Id);
        var receipt = await UploadAsync(Encoding.UTF8.GetBytes("x"), "receipt.pdf", "application/pdf");
        var tag = await CreateTagAsync("2026");
        await PutAsync($"{Url}/{beach.Id}", new { tagIds = new[] { tag.Id } });

        Assert.Equal([beach.Id], await IdsAsync($"?folderId={trips.Id}"));
        Assert.Equal([receipt.Id], await IdsAsync("?root=true"));
        Assert.Equal([receipt.Id, beach.Id], await IdsAsync(""));
        Assert.Equal([beach.Id], await IdsAsync("?category=image"));
        Assert.Equal([receipt.Id], await IdsAsync("?q=RECEI"));
        Assert.Equal([beach.Id], await IdsAsync($"?tagIds={tag.Id}"));

        var tree = (await _client.GetFromJsonAsync<Envelope<TreeNode>>($"{Url}/folders"))!.Data;
        Assert.Equal((1, 2), (tree.RootFileCount, tree.TotalFileCount));
        Assert.Equal(1, tree.Folders.Single().FileCount);
    }

    [Fact]
    public async Task A_file_is_renamed_moved_and_tagged_and_downloads_under_its_new_name()
    {
        await AuthAsync("lib5");
        var file = await UploadAsync(Encoding.UTF8.GetBytes("x"), "scan.pdf", "application/pdf");
        var folder = await CreateFolderAsync("Docs");
        var tag = await CreateTagAsync("Tax");

        var changed = await PutAsync($"{Url}/{file.Id}", new { name = "Income 2026", folderId = folder.Id, tagIds = new[] { tag.Id } });

        Assert.Equal(("Income 2026", folder.Id), (changed.Name, changed.FolderId));
        Assert.Equal([tag.Id], changed.TagIds);

        var download = await _client.GetAsync($"{Url}/{file.Id}/content?download=true");
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("Income 2026.pdf", download.Content.Headers.ContentDisposition.FileName!.Trim('"'));

        var back = await PutAsync($"{Url}/{file.Id}", new { toRoot = true, tagIds = Array.Empty<Guid>() });
        Assert.Null(back.FolderId);
        Assert.Empty(back.TagIds);
    }

    [Fact]
    public async Task Deleting_a_folder_hands_what_it_held_to_its_parent_and_a_folder_cannot_go_under_itself()
    {
        await AuthAsync("lib6");
        var outer = await CreateFolderAsync("Outer");
        var inner = await CreateFolderAsync("Inner", outer.Id);
        var file = await UploadAsync(Encoding.UTF8.GetBytes("x"), "a.txt", "text/plain", inner.Id);

        var cycle = await _client.PutAsJsonAsync($"{Url}/folders/{outer.Id}", new { parentId = inner.Id });
        Assert.Equal(HttpStatusCode.Conflict, cycle.StatusCode);

        Assert.True((await _client.DeleteAsync($"{Url}/folders/{inner.Id}")).IsSuccessStatusCode);
        Assert.Equal([file.Id], await IdsAsync($"?folderId={outer.Id}"));
    }

    [Fact]
    public async Task A_file_in_use_cannot_be_deleted_and_shows_where_it_is_used()
    {
        await AuthAsync("lib7");
        var file = await UploadAsync(Encoding.UTF8.GetBytes("x"), "receipt.pdf", "application/pdf");
        var spare = await UploadAsync(Encoding.UTF8.GetBytes("y"), "spare.pdf", "application/pdf");
        FakeLibraryUsageSource.Use(file.Id, "Transaction Mercado");
        try
        {
            var refused = await _client.DeleteAsync($"{Url}/{file.Id}");
            Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
            Assert.Contains("Files.LibraryFileInUse", await refused.Content.ReadAsStringAsync());

            var detail = (await _client.GetFromJsonAsync<Envelope<DetailNode>>($"{Url}/{file.Id}"))!.Data;
            Assert.Equal("Transaction Mercado", detail.Usages.Single().Label);
            Assert.Equal([spare.Id], await IdsAsync("?unused=true"));
        }
        finally
        {
            FakeLibraryUsageSource.Release(file.Id);
        }

        Assert.True((await _client.DeleteAsync($"{Url}/{file.Id}")).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{file.Id}/content")).StatusCode);
    }

    [Fact]
    public async Task A_module_upload_lands_in_its_folder_created_once_and_opens_through_the_port()
    {
        var userId = await AuthAsync("lib8");
        using var scope = _factory.Services.CreateScope();
        var library = scope.ServiceProvider.GetRequiredService<ILibrary>();

        var first = await library.AddAsync(userId, LibraryModules.Finances, "nf.pdf", "application/pdf", [1, 2, 3]);
        var second = await library.AddAsync(userId, LibraryModules.Finances, "nf2.pdf", "application/pdf", [4]);
        var empty = await library.AddAsync(userId, LibraryModules.Finances, "nf3.pdf", "application/pdf", []);

        Assert.Equal("Files.LibraryFileEmpty", empty.ErrorCode);
        var folder = (await _client.GetFromJsonAsync<Envelope<TreeNode>>($"{Url}/folders"))!.Data.Folders.Single();
        Assert.Equal(("Finances", "finances", 2), (folder.Name, folder.Module, folder.FileCount));

        var opened = await library.OpenAsync(userId, first.File!.Id);
        Assert.Equal([1, 2, 3], opened!.Content);
        Assert.Equal(2, (await library.GetManyAsync(userId, [first.File.Id, second.File!.Id, Guid.NewGuid()])).Count);
        Assert.Null(await library.GetAsync(Guid.NewGuid(), first.File.Id));
    }

    [Fact]
    public async Task Tag_names_are_unique_per_user_regardless_of_case()
    {
        await AuthAsync("lib9");
        await CreateTagAsync("Work");
        var duplicate = await _client.PostAsJsonAsync($"{Url}/tags", new { name = "work" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Another_users_file_is_not_found()
    {
        await AuthAsync("lib-owner");
        var file = await UploadAsync(Encoding.UTF8.GetBytes("x"), "secret.txt", "text/plain");

        await AuthAsync("lib-intruder");
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{file.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{file.Id}/content")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Url}/{file.Id}")).StatusCode);
        Assert.Empty(await IdsAsync(""));
    }

    private static byte[] Png(int width, int height)
    {
        using var image = new Image<Rgba32>(width, height, new Rgba32(30, 120, 200));
        using var output = new MemoryStream();
        image.SaveAsPng(output);
        return output.ToArray();
    }

    private async Task<Guid> AuthAsync(string username)
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);
        return (await _client.GetFromJsonAsync<Envelope<MeNode>>("/api/v1/identity/me"))!.Data.Id;
    }

    private async Task<HttpResponseMessage> PostFileAsync(byte[] content, string fileName, string contentType, Guid? folderId = null)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        if (folderId is { } id)
            form.Add(new StringContent(id.ToString()), "folderId");
        return await _client.PostAsync(Url, form);
    }

    private async Task<FileNode> UploadAsync(byte[] content, string fileName, string contentType, Guid? folderId = null)
    {
        var response = await PostFileAsync(content, fileName, contentType, folderId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<FileNode>>())!.Data;
    }

    private async Task<FileNode> PutAsync(string url, object body)
    {
        var response = await _client.PutAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<FileNode>>())!.Data;
    }

    private async Task<IReadOnlyList<Guid>> IdsAsync(string qs) =>
        [.. (await _client.GetFromJsonAsync<Envelope<PageNode>>($"{Url}{qs}"))!.Data.Items.Select(f => f.Id)];

    private async Task<FolderNode> CreateFolderAsync(string name, Guid? parentId = null)
    {
        var response = await _client.PostAsJsonAsync($"{Url}/folders", new { name, parentId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<FolderNode>>())!.Data;
    }

    private async Task<TagNode> CreateTagAsync(string name)
    {
        var response = await _client.PostAsJsonAsync($"{Url}/tags", new { name });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<TagNode>>())!.Data;
    }

    private sealed record Envelope<T>(T Data);
    private sealed record FileNode(
        Guid Id, Guid? FolderId, string Name, string? Extension, string Category, int? Width, int? Height,
        bool HasThumbnail, IReadOnlyList<Guid> TagIds);
    private sealed record PageNode(IReadOnlyList<FileNode> Items, bool HasMore);
    private sealed record UsageNode(Guid FileId, string Module, string Label);
    private sealed record DetailNode(FileNode File, IReadOnlyList<UsageNode> Usages);
    private sealed record FolderNode(Guid Id, Guid? ParentId, string Name, string? Module, int FileCount);
    private sealed record TreeNode(IReadOnlyList<FolderNode> Folders, int RootFileCount, int TotalFileCount);
    private sealed record TagNode(Guid Id, string Name);
    private sealed record MeNode(Guid Id);
}
