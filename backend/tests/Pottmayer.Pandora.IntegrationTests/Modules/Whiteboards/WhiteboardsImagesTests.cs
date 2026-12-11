using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>Board images end to end: upload, serve the original and the preview, refuse what is not an image.</summary>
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
            Assert.Equal((1024, 512), (decoded.Width, decoded.Height));

        // A small image is its own preview.
        var small = (await (await UploadAsync(_client, Png(100, 50), "icon.png", "image/png"))
            .Content.ReadFromJsonAsync<Envelope<ImageNode>>())!.Data;
        Assert.Equal("image/png", (await _client.GetAsync($"{Url}/{small.Id}/preview")).Content.Headers.ContentType!.MediaType);

        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await UploadAsync(_client, "not an image"u8.ToArray(), "notes.txt", "text/plain")).StatusCode);

        var other = _factory.CreateClient();
        await IdentityHelper.AuthenticateAsync(other, _factory.ConnectionString, "wb-images2@example.com", "wb-images2");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"{Url}/{image.Id}")).StatusCode);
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
}
