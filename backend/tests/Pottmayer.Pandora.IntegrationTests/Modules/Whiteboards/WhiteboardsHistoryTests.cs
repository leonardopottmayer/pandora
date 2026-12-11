using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>A board's history and picture end to end.</summary>
[Collection("Integration")]
public sealed class WhiteboardsHistoryTests : IAsyncLifetime
{
    private const string Url = "/api/v1/whiteboards/boards";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WhiteboardsHistoryTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static string Doc(int stickies) =>
        "{\"version\":1,\"items\":[" + string.Join(",", Enumerable.Range(0, stickies).Select(i =>
            $$$"""{"id":"s{{{i}}}","type":"sticky","x":0,"y":0,"w":200,"h":200,"rotation":0,"z":{{{i}}},"data":{}}""")) + "]}";

    [Fact]
    public async Task Saves_keep_history_and_a_version_can_be_named_renamed_and_restored()
    {
        await AuthAsync("wb-history1");
        var board = await CreateAsync();

        // The first save keeps the empty board; the next one, minutes later, keeps nothing.
        var v1 = await SaveAsync(board.Id, Doc(1), board.Version);
        var v2 = await SaveAsync(board.Id, Doc(2), v1);
        var history = await HistoryAsync(board.Id);
        var first = Assert.Single(history);
        Assert.Equal(("edit", 0), (first.Source, first.ItemCount));

        var named = await ReadAsync<Entry>(await _client.PostAsJsonAsync($"{Url}/{board.Id}/versions", new { name = "  Two stickies " }));
        Assert.Equal(("named", "Two stickies", 2), (named.Source, named.Name, named.ItemCount));
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Url}/{board.Id}/versions", new { name = " " })).StatusCode);

        (await _client.PatchAsJsonAsync($"{Url}/{board.Id}/versions/{first.Number}", new { name = "Empty" })).EnsureSuccessStatusCode();
        var opened = await _client.GetFromJsonAsync<Envelope<VersionNode>>($"{Url}/{board.Id}/versions/{first.Number}");
        Assert.Equal(("Empty", 0), (opened!.Data.Name, opened.Data.Document.GetProperty("items").GetArrayLength()));

        // A restore from a stale version is refused; from the current one it brings the empty board back.
        Assert.Equal(HttpStatusCode.Conflict,
            (await _client.PostAsJsonAsync($"{Url}/{board.Id}/versions/{first.Number}/restore", new { expectedVersion = v1 })).StatusCode);
        var restored = await ReadAsync<VersionOnly>(
            await _client.PostAsJsonAsync($"{Url}/{board.Id}/versions/{first.Number}/restore", new { expectedVersion = v2 }));
        var reopened = (await _client.GetFromJsonAsync<Envelope<BoardNode>>($"{Url}/{board.Id}"))!.Data;
        Assert.Equal((restored.Version, 0), (reopened.Version, reopened.ItemCount));

        var newest = (await HistoryAsync(board.Id))[0];
        Assert.Equal(("restore", first.Number, 2), (newest.Source, newest.RestoredFrom, newest.ItemCount));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{board.Id}/versions/999")).StatusCode);
    }

    [Fact]
    public async Task A_picture_is_stored_served_replaced_and_deleted_with_its_board()
    {
        await AuthAsync("wb-picture1");
        var board = await CreateAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{board.Id}/picture")).StatusCode);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PutPictureAsync(board.Id, Png(3000, 100))).StatusCode);
        (await PutPictureAsync(board.Id, Png(400, 300, 1))).EnsureSuccessStatusCode();
        (await PutPictureAsync(board.Id, Png(400, 300, 2))).EnsureSuccessStatusCode();

        var picture = await _client.GetAsync($"{Url}/{board.Id}/picture");
        Assert.Equal("image/png", picture.Content.Headers.ContentType!.MediaType);
        Assert.Equal(Png(400, 300, 2), await picture.Content.ReadAsByteArrayAsync());
        Assert.True(Assert.Single((await _client.GetFromJsonAsync<Envelope<List<BoardNode>>>(Url))!.Data).HasPicture);
        Assert.Equal(1, await BlobCountAsync());

        (await _client.DeleteAsync($"{Url}/{board.Id}")).EnsureSuccessStatusCode();
        Assert.Equal(0, await BlobCountAsync());
    }

    /// <summary>A PNG's signature and IHDR size, then <paramref name="mark"/> so two pictures differ.</summary>
    private static byte[] Png(int width, int height, byte mark = 0)
    {
        var bytes = new byte[25];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52 }.CopyTo(bytes, 0);
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(16), width);
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(20), height);
        bytes[24] = mark;
        return bytes;
    }

    private Task<HttpResponseMessage> PutPictureAsync(Guid id, byte[] png)
    {
        var file = new ByteArrayContent(png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        var form = new MultipartFormDataContent
        {
            { file, "file", "picture.png" }, { new StringContent("1"), "version" }, { new StringContent("0"), "x" },
            { new StringContent("0"), "y" }, { new StringContent("800"), "w" }, { new StringContent("600"), "h" },
        };
        return _client.PutAsync($"{Url}/{id}/picture", form);
    }

    private async Task<long> BlobCountAsync()
    {
        await using var connection = new NpgsqlConnection(_factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("select count(*) from whiteboards.wbd006_file_blob", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<BoardNode> CreateAsync() =>
        await ReadAsync<BoardNode>(await _client.PostAsJsonAsync(Url, new { name = "Plan" }));

    private async Task<int> SaveAsync(Guid id, string document, int version) =>
        (await ReadAsync<VersionOnly>(await _client.PutAsJsonAsync($"{Url}/{id}/content",
            new { document = JsonDocument.Parse(document).RootElement, version }))).Version;

    private async Task<List<Entry>> HistoryAsync(Guid id) =>
        (await _client.GetFromJsonAsync<Envelope<List<Entry>>>($"{Url}/{id}/versions"))!.Data;

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private sealed record Envelope<T>(T Data);
    private sealed record BoardNode(Guid Id, int ItemCount, int Version, bool HasPicture);
    private sealed record VersionOnly(int Version);
    private sealed record Entry(long Number, string Source, long? RestoredFrom, string? Name, int ItemCount);
    private sealed record VersionNode(string? Name, JsonElement Document);
}
