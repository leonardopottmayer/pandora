using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>
/// Q1 end to end: the board list, the document saved whole with its version (409 when stale), the document checks,
/// archive, delete and owner scoping.
/// </summary>
[Collection("Integration")]
public sealed class WhiteboardsTests : IAsyncLifetime
{
    private const string Url = "/api/v1/whiteboards/boards";
    private const string ImagesUrl = "/api/v1/whiteboards/images";

    private const string TwoItems = """
        {"version":1,"items":[
          {"id":"a","type":"sticky","x":0,"y":0,"w":200,"h":200,"rotation":0,"z":1,"style":{"fill":"yellow"},"text":[]},
          {"id":"b","type":"future-type","x":10,"y":10,"w":5,"h":5,"rotation":0,"z":2,"extra":{"kept":true}}]}
        """;

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WhiteboardsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Create_save_and_reopen_as_it_was()
    {
        await AuthAsync("wbd1");

        var board = await CreateAsync(" Plan ");
        Assert.Equal("Plan", board.Name);
        Assert.Equal(1, board.Version);
        Assert.Equal(0, board.Document.GetProperty("items").GetArrayLength());

        var saved = await SaveAsync(board.Id, TwoItems, 1);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(2, (await saved.Content.ReadFromJsonAsync<Envelope<VersionNode>>())!.Data.Version);

        var reopened = await GetAsync(board.Id);
        Assert.Equal(2, reopened.Version);
        Assert.Equal(2, reopened.ItemCount);
        var items = reopened.Document.GetProperty("items");
        Assert.True(items[1].GetProperty("extra").GetProperty("kept").GetBoolean());

        var listed = Assert.Single(await ListAsync(""));
        Assert.Equal(2, listed.ItemCount);
        Assert.NotNull(listed.UpdatedAt);
    }

    [Fact]
    public async Task A_stale_save_is_a_conflict_and_a_bad_document_is_refused()
    {
        await AuthAsync("wbd2");
        var board = await CreateAsync("Plan");
        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(board.Id, TwoItems, 1)).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await SaveAsync(board.Id, TwoItems, 1)).StatusCode);

        var bad = await SaveAsync(board.Id, """{"version":1,"items":[{"id":"a","type":"sticky","x":0,"y":0,"w":-1,"h":1,"rotation":0,"z":0}]}""", 2);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bad.StatusCode);
        Assert.Contains("items[0].w must be positive", await bad.Content.ReadAsStringAsync());
        Assert.Equal(2, (await GetAsync(board.Id)).Version);
    }

    [Fact]
    public async Task Rename_archive_and_delete()
    {
        await AuthAsync("wbd3");
        var board = await CreateAsync("Plan");

        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"{Url}/{board.Id}", new { name = "Roadmap" })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.PutAsJsonAsync($"{Url}/{board.Id}", new { name = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsync($"{Url}/{board.Id}/archive", null)).StatusCode);
        Assert.Empty(await ListAsync(""));
        Assert.Equal("Roadmap", Assert.Single(await ListAsync("?archived=true")).Name);

        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Url}/{board.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{board.Id}")).StatusCode);
    }

    [Fact]
    public async Task Another_users_board_is_not_found()
    {
        await AuthAsync("wbd-owner");
        var board = await CreateAsync("Mine");

        await AuthAsync("wbd-intruder");
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{board.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SaveAsync(board.Id, TwoItems, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Url}/{board.Id}")).StatusCode);
        Assert.Empty(await ListAsync(""));
    }

    [Fact]
    public async Task Upload_an_image_serve_it_and_put_it_on_a_board()
    {
        await AuthAsync("wbd-images");
        var board = await CreateAsync("Pictures");

        var upload = await UploadAsync(Png(2048, 1024), "wide.png", board.Id);
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var image = (await upload.Content.ReadFromJsonAsync<Envelope<ImageNode>>())!.Data;
        Assert.Equal((2048, 1024, "wide.png"), (image.Width, image.Height, image.Name));

        var original = await _client.GetAsync($"{ImagesUrl}/{image.Id}");
        Assert.Equal("image/png", original.Content.Headers.ContentType!.MediaType);
        Assert.Contains("immutable", original.Headers.CacheControl!.ToString());
        var preview = await _client.GetAsync($"{ImagesUrl}/{image.Id}/preview");
        Assert.Equal("image/webp", preview.Content.Headers.ContentType!.MediaType);

        // A small image is its own preview.
        var small = (await (await UploadAsync(Png(64, 32), "small.png")).Content.ReadFromJsonAsync<Envelope<ImageNode>>())!.Data;
        Assert.Equal("image/png", (await _client.GetAsync($"{ImagesUrl}/{small.Id}/preview")).Content.Headers.ContentType!.MediaType);

        var document = $$"""
            {"version":1,"items":[{"id":"i","type":"image","x":0,"y":0,"w":800,"h":400,"rotation":0,"z":1,"image":"{{image.Id}}","name":"wide.png"},
            {"id":"p","type":"pen","x":0,"y":0,"w":10,"h":10,"rotation":0,"z":2,"points":[0,0,1,1]}]}
            """;
        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(board.Id, document, 1)).StatusCode);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await UploadAsync([1, 2, 3], "fake.png")).StatusCode);

        await AuthAsync("wbd-images-intruder");
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{ImagesUrl}/{image.Id}")).StatusCode);
    }

    [Fact]
    public async Task Start_a_board_from_a_template_and_save_one()
    {
        await AuthAsync("wbd-templates");
        var builtIn = await TemplatesAsync();
        Assert.Equal(
            ["bpmn-process", "brainstorm", "cloud-architecture", "concept-map", "cross-functional", "data-flow", "decision-tree",
                "er-diagram", "fishbone", "flowchart", "kanban", "mind-map", "org-chart", "retrospective", "t-chart", "uml-class",
                "venn", "weekly-plan"],
            builtIn.Select(t => t.Id));
        Assert.All(builtIn, t => Assert.True(t.BuiltIn && t.ItemCount > 0));
        // Every built-in one makes a valid board, and draws only shapes the web knows (spec Q7 D3).
        foreach (var t in builtIn)
        {
            var made = await CreateFromAsync(t.Name, t.Id);
            foreach (var item in made.Document.GetProperty("items").EnumerateArray())
                if (item.TryGetProperty("shape", out var shape))
                    Assert.True(ShapeCatalog.Find(shape.GetString()) is not null, $"{t.Id}: {shape.GetString()}");
        }


        var kanban = await CreateFromAsync("Sprint", "kanban");
        Assert.Equal(builtIn.Single(t => t.Id == "kanban").ItemCount, kanban.ItemCount);
        Assert.Equal(kanban.ItemCount, kanban.Document.GetProperty("items").GetArrayLength());

        var saved = await _client.PostAsJsonAsync($"{Url}/{kanban.Id}/save-as-template", new { name = "My kanban" });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var template = (await saved.Content.ReadFromJsonAsync<Envelope<SummaryNode>>())!.Data;

        // A template stays out of the board list and shows among the templates, after the built-in ones.
        Assert.DoesNotContain(await ListAsync(""), b => b.Id == template.Id);
        var all = await TemplatesAsync();
        Assert.Equal((template.Id.ToString(), false), (all[^1].Id, all[^1].BuiltIn));

        var copy = await CreateFromAsync("Sprint 2", template.Id.ToString());
        Assert.Equal(kanban.ItemCount, copy.ItemCount);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PostAsJsonAsync(Url, new { name = "x", templateId = "nope" })).StatusCode);
        // A board is not a template.
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PostAsJsonAsync(Url, new { name = "x", templateId = kanban.Id.ToString() })).StatusCode);

        await AuthAsync("wbd-templates-intruder");
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PostAsJsonAsync(Url, new { name = "x", templateId = template.Id.ToString() })).StatusCode);
    }

    [Fact]
    public async Task Keep_the_picture_the_web_takes()
    {
        await AuthAsync("wbd-picture");
        var board = await CreateAsync("Seen");
        Assert.False((await ListAsync("")).Single(b => b.Id == board.Id).HasPicture);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{board.Id}/picture")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await PutPictureAsync(board.Id, Png(400, 200))).StatusCode);
        Assert.True((await ListAsync("")).Single(b => b.Id == board.Id).HasPicture);
        var picture = await _client.GetAsync($"{Url}/{board.Id}/picture");
        Assert.Equal("image/png", picture.Content.Headers.ContentType!.MediaType);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PutPictureAsync(board.Id, Png(3000, 100))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PutPictureAsync(board.Id, [1, 2, 3])).StatusCode);
    }

    private async Task<HttpResponseMessage> PutPictureAsync(Guid id, byte[] content)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "picture.png");
        foreach (var (k, v) in new[] { ("version", "1"), ("x", "0"), ("y", "0"), ("w", "800"), ("h", "400") })
            form.Add(new StringContent(v), k);
        return await _client.PutAsync($"{Url}/{id}/picture", form);
    }

    private async Task<IReadOnlyList<TemplateNode>> TemplatesAsync() =>
        (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<TemplateNode>>>("/api/v1/whiteboards/templates"))!.Data;

    private async Task<BoardNode> CreateFromAsync(string name, string templateId)
    {
        var response = await _client.PostAsJsonAsync(Url, new { name, templateId });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<BoardNode>>())!.Data;
    }

    private static byte[] Png(int width, int height)
    {
        using var image = new Image<Rgba32>(width, height, new Rgba32(30, 120, 200));
        using var output = new MemoryStream();
        image.SaveAsPng(output);
        return output.ToArray();
    }

    private async Task<HttpResponseMessage> UploadAsync(byte[] content, string fileName, Guid? boardId = null)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", fileName);
        if (boardId is { } id) form.Add(new StringContent(id.ToString()), "boardId");
        return await _client.PostAsync(ImagesUrl, form);
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<BoardNode> CreateAsync(string name)
    {
        var response = await _client.PostAsJsonAsync(Url, new { name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<BoardNode>>())!.Data;
    }

    private async Task<BoardNode> GetAsync(Guid id) =>
        (await _client.GetFromJsonAsync<Envelope<BoardNode>>($"{Url}/{id}"))!.Data;

    private async Task<IReadOnlyList<SummaryNode>> ListAsync(string qs) =>
        (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<SummaryNode>>>($"{Url}{qs}"))!.Data;

    private Task<HttpResponseMessage> SaveAsync(Guid id, string document, int version) =>
        _client.PutAsJsonAsync($"{Url}/{id}/content", new { document = JsonDocument.Parse(document).RootElement, version });

    private sealed record Envelope<T>(T Data);

    private sealed record BoardNode(Guid Id, string Name, int ItemCount, int Version, JsonElement Document);

    private sealed record SummaryNode(Guid Id, string Name, bool Archived, int ItemCount, DateTimeOffset? UpdatedAt, bool HasPicture);

    private sealed record TemplateNode(string Id, string Name, bool BuiltIn, int ItemCount);

    private sealed record VersionNode(int Version);

    private sealed record ImageNode(Guid Id, string Name, int Width, int Height);
}
