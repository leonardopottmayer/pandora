using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Pottmayer.Pandora.IntegrationTests.Support;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Notes;

/// <summary>
/// Covers what notes embed, now library files: an upload from a note lands in the library's Notes
/// folder, its bytes and thumbnail are served at the URLs pages keep, a page that shows a file is a use
/// the library lists and that keeps the file from being deleted, and another user's files stay out.
/// </summary>
[Collection("Integration")]
public sealed class MediaTests : IAsyncLifetime
{
    private const string Url = "/api/v1/notes/media";
    private const string LibraryUrl = "/api/v1/files/library";
    private const string PagesUrl = "/api/v1/notes/pages";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public MediaTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Requires_authentication()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync($"{Url}/lookup")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync($"{Url}/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task An_upload_lands_in_the_libraries_Notes_folder_with_its_thumbnail_cached_for_good()
    {
        await AuthAsync("media1");
        var png = Png(800, 600);

        var item = await UploadAsync(png, "beach.png", "image/png");

        Assert.Equal(("image", "beach.png", (int?)800, (int?)600), (item.Kind, item.Name, item.Width, item.Height));
        Assert.Equal($"{Url}/{item.Id}", item.Url);
        Assert.Equal($"{Url}/{item.Id}/thumbnail", item.ThumbnailUrl);

        var original = await _client.GetAsync(item.Url);
        Assert.Equal(png, await original.Content.ReadAsByteArrayAsync());
        Assert.Contains("immutable", original.Headers.CacheControl!.ToString());

        var thumbnail = await _client.GetAsync(item.ThumbnailUrl);
        Assert.Equal("image/webp", thumbnail.Content.Headers.ContentType!.MediaType);
        using var decoded = Image.Load(await thumbnail.Content.ReadAsByteArrayAsync());
        Assert.Equal((400, 300), (decoded.Width, decoded.Height));

        var notesFolder = (await TreeAsync()).Folders.Single(f => f.Module == "notes");
        Assert.Equal(notesFolder.Id, (await LibraryFileAsync(item.Id)).File.FolderId);
    }

    [Fact]
    public async Task A_file_and_an_unreadable_image_are_files_and_an_empty_one_is_refused()
    {
        await AuthAsync("media2");

        var pdf = await UploadAsync(Encoding.UTF8.GetBytes("%PDF-1.7 not really"), "receipt.pdf", "application/pdf");
        var broken = await UploadAsync(Encoding.UTF8.GetBytes("not an image"), "broken.png", "image/png");

        Assert.Equal(("file", (string?)null), (pdf.Kind, pdf.ThumbnailUrl));
        Assert.Equal("file", broken.Kind);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostFileAsync([], "empty.png", "image/png")).StatusCode);
    }

    [Fact]
    public async Task A_page_showing_a_file_is_a_use_that_keeps_it_from_being_deleted()
    {
        await AuthAsync("media3");
        var beach = await UploadAsync(Png(10, 10), "beach.png", "image/png");
        var spare = await UploadAsync(Png(10, 10), "spare.png", "image/png");

        var page = await CreatePageAsync("Trip", NoteBlocks.Doc(NoteBlocks.Image(beach.Id)));

        var usages = (await LibraryFileAsync(beach.Id)).Usages;
        Assert.Contains(usages, u => (u.Module, u.Label, u.Url) == ("notes", "Trip", $"/notes/{page}"));
        Assert.Equal([spare.Id], await UnusedAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"{LibraryUrl}/{beach.Id}")).StatusCode);

        // Taking the image block out takes the use away.
        Assert.Equal(HttpStatusCode.OK,
            (await _client.PutAsJsonAsync($"{PagesUrl}/{page}", new { title = "Trip", content = NoteBlocks.Text("No pictures.") })).StatusCode);
        Assert.Equal(2, (await UnusedAsync()).Count);

        // So does deleting the page; then the file can go.
        await _client.PutAsJsonAsync($"{PagesUrl}/{page}", new { title = "Trip", content = NoteBlocks.Doc(NoteBlocks.Image(beach.Id)) });
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{PagesUrl}/{page}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{LibraryUrl}/{beach.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(beach.Url)).StatusCode);
    }

    [Fact]
    public async Task A_page_icon_from_the_library_is_a_use_until_the_icon_changes()
    {
        await AuthAsync("media-icon");
        var logo = await UploadAsync(Png(10, 10), "logo.png", "image/png");
        var page = await CreatePageAsync("Brand", NoteBlocks.Text("No pictures."));

        await _client.PutAsJsonAsync($"{PagesUrl}/{page}", new { title = "Brand", icon = $"media:{logo.Id}", content = NoteBlocks.Text("No pictures.") });
        Assert.Empty(await UnusedAsync());

        await _client.PutAsJsonAsync($"{PagesUrl}/{page}", new { title = "Brand", icon = "fas:house:blue", content = NoteBlocks.Text("No pictures.") });
        Assert.Equal([logo.Id], await UnusedAsync());
    }

    [Fact]
    public async Task Lookup_answers_only_the_users_files()
    {
        await AuthAsync("media-other");
        var theirs = await UploadAsync(Encoding.UTF8.GetBytes("y"), "b.pdf", "application/pdf");

        await AuthAsync("media4");
        var mine = await UploadAsync(Encoding.UTF8.GetBytes("x"), "a.pdf", "application/pdf");

        var found = await _client.GetFromJsonAsync<Envelope<IReadOnlyList<MediaNode>>>(
            $"{Url}/lookup?ids={mine.Id}&ids={theirs.Id}&ids={Guid.NewGuid()}");

        Assert.Equal([mine.Id], found!.Data.Select(i => i.Id));
    }

    [Fact]
    public async Task Another_users_file_in_a_page_is_neither_shown_nor_a_use()
    {
        await AuthAsync("media-owner");
        var theirs = await UploadAsync(Png(10, 10), "theirs.png", "image/png");

        await AuthAsync("media-intruder");
        await CreatePageAsync("Copy", NoteBlocks.Doc(NoteBlocks.Image(theirs.Id)));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(theirs.Url)).StatusCode);

        var owner = await IdentityHelper.SignInAsync(_client, "media-owner");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);
        Assert.Equal([theirs.Id], await UnusedAsync());
    }

    private static byte[] Png(int width, int height)
    {
        using var image = new Image<Rgba32>(width, height, new Rgba32(30, 120, 200));
        using var output = new MemoryStream();
        image.SaveAsPng(output);
        return output.ToArray();
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<HttpResponseMessage> PostFileAsync(byte[] content, string fileName, string contentType)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return await _client.PostAsync(Url, form);
    }

    private async Task<MediaNode> UploadAsync(byte[] content, string fileName, string contentType)
    {
        var response = await PostFileAsync(content, fileName, contentType);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<MediaNode>>())!.Data;
    }

    private async Task<Guid> CreatePageAsync(string title, object content)
    {
        var response = await _client.PostAsJsonAsync(PagesUrl, new { title, content });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<PageNode>>())!.Data.Id;
    }

    private async Task<TreeNode> TreeAsync()
        => (await _client.GetFromJsonAsync<Envelope<TreeNode>>($"{LibraryUrl}/folders"))!.Data;

    private async Task<FileDetailNode> LibraryFileAsync(Guid id)
        => (await _client.GetFromJsonAsync<Envelope<FileDetailNode>>($"{LibraryUrl}/{id}"))!.Data;

    private async Task<IReadOnlyList<Guid>> UnusedAsync()
        => [.. (await _client.GetFromJsonAsync<Envelope<FilePageNode>>($"{LibraryUrl}?unused=true"))!.Data.Items.Select(f => f.Id).Order()];

    private sealed record Envelope<T>(T Data);
    private sealed record MediaNode(Guid Id, string Kind, string Name, int? Width, int? Height, string Url, string? ThumbnailUrl);
    private sealed record PageNode(Guid Id);
    private sealed record FolderNode(Guid Id, string? Module);
    private sealed record TreeNode(IReadOnlyList<FolderNode> Folders);
    private sealed record FileNode(Guid Id, Guid? FolderId);
    private sealed record FilePageNode(IReadOnlyList<FileNode> Items);
    private sealed record UsageNode(string Module, string Label, string? Url);
    private sealed record FileDetailNode(FileNode File, IReadOnlyList<UsageNode> Usages);
}
