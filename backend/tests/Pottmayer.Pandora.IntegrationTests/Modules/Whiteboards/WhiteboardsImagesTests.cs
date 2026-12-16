using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>
/// Board images end to end: upload into the library, serve the original and the preview (the library thumbnail),
/// refuse what is not an image, reuse a library image, and keep the library from deleting one a board shows.
/// </summary>
[Collection("Integration")]
public sealed class WhiteboardsImagesTests : IAsyncLifetime
{
    private const string Url = "/api/v1/whiteboards/images";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WhiteboardsImagesTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_large_image_gets_a_preview_and_only_its_owner_reads_it()
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "wb-images1@example.com", "wb-images1");

        var response = await UploadAsync(_client, Png(2000, 1000), "photo.png", "image/png");
        response.EnsureSuccessStatusCode();
        var image = (await response.Content.ReadFromJsonAsync<Envelope<ImageNode>>())!.Data;
        Assert.Equal(("photo.png", 2000, 1000), (image.Name, image.Width, image.Height));

        var original = await _client.GetAsync($"{Url}/{image.Id}");
        Assert.Equal("image/png", original.Content.Headers.ContentType!.MediaType);
        var preview = await _client.GetAsync($"{Url}/{image.Id}/preview");
        Assert.Equal("image/webp", preview.Content.Headers.ContentType!.MediaType);
        using (var decoded = Image.Load(await preview.Content.ReadAsByteArrayAsync()))
            Assert.Equal((400, 200), (decoded.Width, decoded.Height));

        // A small image is its own preview.
        var small = (await (await UploadAsync(_client, Png(100, 50), "icon.png", "image/png"))
            .Content.ReadFromJsonAsync<Envelope<ImageNode>>())!.Data;
        Assert.Equal("image/png", (await _client.GetAsync($"{Url}/{small.Id}/preview")).Content.Headers.ContentType!.MediaType);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await UploadAsync(_client, "not an image"u8.ToArray(), "notes.txt", "text/plain")).StatusCode);

        var other = _factory.CreateClient();
        await IdentityHelper.AuthenticateAsync(other, _factory.ConnectionString, "wb-images2@example.com", "wb-images2");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"{Url}/{image.Id}")).StatusCode);
    }

    [Fact]
    public async Task A_library_image_goes_on_a_board_and_the_library_keeps_it_while_shown()
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "wb-images3@example.com", "wb-images3");
        var uploaded = (await (await UploadAsync(_client, Png(300, 200), "map.png", "image/png"))
            .Content.ReadFromJsonAsync<Envelope<ImageNode>>())!.Data;
        var fileId = await LibraryFileIdAsync(uploaded.Id);

        // The same library file, made available again: a new image id, the file's name and size.
        var again = await _client.PostAsJsonAsync($"{Url}/from-library", new { libraryFileId = fileId });
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var image = (await again.Content.ReadFromJsonAsync<Envelope<ImageNode>>())!.Data;
        Assert.NotEqual(uploaded.Id, image.Id);
        Assert.Equal(("map.png", 300, 200), (image.Name, image.Width, image.Height));

        var board = (await (await _client.PostAsJsonAsync("/api/v1/whiteboards/boards", new { name = "Trip" }))
            .Content.ReadFromJsonAsync<Envelope<BoardNode>>())!.Data;
        var document = $$$"""{"version":1,"items":[{"id":"i","type":"image","x":0,"y":0,"w":300,"h":200,"rotation":0,"z":1,"data":{"image":"{{{image.Id}}}","name":"map.png"}}]}""";
        (await _client.PutAsJsonAsync($"/api/v1/whiteboards/boards/{board.Id}/content",
            new { document = JsonDocument.Parse(document).RootElement, version = board.Version })).EnsureSuccessStatusCode();

        var libraryFile = $"/api/v1/files/library/{fileId}";
        var usage = Assert.Single((await _client.GetFromJsonAsync<Envelope<LibraryDetailNode>>(libraryFile))!.Data.Usages);
        Assert.Equal(("whiteboards", "Trip", $"/whiteboards/{board.Id}"), (usage.Module, usage.Label, usage.Url));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync(libraryFile)).StatusCode);

        // Off the board, the library may delete it.
        (await _client.PutAsJsonAsync($"/api/v1/whiteboards/boards/{board.Id}/content",
            new { document = JsonDocument.Parse("""{"version":1,"items":[]}""").RootElement, version = board.Version + 1 })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync(libraryFile)).StatusCode);

        var notAnImage = await _client.PostAsJsonAsync($"{Url}/from-library", new { libraryFileId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.NotFound, notAnImage.StatusCode);
    }

    private async Task<Guid> LibraryFileIdAsync(Guid imageId)
    {
        await using var connection = new NpgsqlConnection(_factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("select library_file_id from whiteboards.wbd005_image where id = $1", connection);
        command.Parameters.AddWithValue(imageId);
        return (Guid)(await command.ExecuteScalarAsync())!;
    }

    private static byte[] Png(int width, int height)
    {
        using var image = new Image<Rgba32>(width, height, new Rgba32(40, 120, 200));
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return stream.ToArray();
    }

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, byte[] bytes, string name, string type)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(type);
        return client.PostAsync(Url, new MultipartFormDataContent { { file, "file", name } });
    }

    private sealed record Envelope<T>(T Data);
    private sealed record ImageNode(Guid Id, string Name, int Width, int Height);
    private sealed record BoardNode(Guid Id, int Version);
    private sealed record UsageNode(string Module, string Label, string Url);
    private sealed record LibraryDetailNode(IReadOnlyList<UsageNode> Usages);
}
