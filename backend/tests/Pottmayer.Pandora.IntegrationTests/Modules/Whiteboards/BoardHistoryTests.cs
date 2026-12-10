using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>
/// Whiteboards 2 W8: versions kept by the web's saves at the 10-minute checkpoints, named versions, restore (which
/// keeps the state it replaces), pruning past 100 unnamed versions, and versions gone with their board.
/// </summary>
[Collection("Integration")]
public sealed class BoardHistoryTests : IAsyncLifetime
{
    private const string Url = "/api/v1/whiteboards/boards";

    private static string Doc(int stickies) => JsonSerializer.Serialize(new
    {
        version = 1,
        items = Enumerable.Range(0, stickies).Select(i => new
        {
            id = $"s{i}", type = "sticky", x = i * 10, y = 0, w = 200, h = 200, rotation = 0, z = i, style = new { fill = "yellow" }, text = Array.Empty<object>(),
        }),
    });

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public BoardHistoryTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Saves_keep_checkpoints_and_a_restore_can_be_taken_back()
    {
        await AuthAsync("wbh1");
        var board = await CreateAsync();

        // The first save keeps the state it replaces (the empty board); the next ones, within 10 minutes, keep none.
        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(board, Doc(1), 1)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(board, Doc(2), 2)).StatusCode);
        var first = Assert.Single(await VersionsAsync(board));
        Assert.Equal((1L, "edit", 0), (first.Number, first.Source, first.ItemCount));

        // Ten minutes later the next save keeps the state before it; a save that changes nothing keeps nothing.
        await AgeVersionsAsync(board, minutes: 11);
        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(board, Doc(2), 3)).StatusCode);
        Assert.Single(await VersionsAsync(board));
        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(board, Doc(3), 4)).StatusCode);
        var second = (await VersionsAsync(board))[0];
        Assert.Equal((2L, "edit", 2), (second.Number, second.Source, second.ItemCount));

        // Save version: the current state with a name.
        var named = await _client.PostAsJsonAsync($"{Url}/{board}/versions", new { name = "  Before the redesign " });
        Assert.Equal(HttpStatusCode.OK, named.StatusCode);
        var saved = (await named.Content.ReadFromJsonAsync<Envelope<EntryNode>>())!.Data;
        Assert.Equal((3L, "named", "Before the redesign", 3), (saved.Number, saved.Source, saved.Name, saved.ItemCount));
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Url}/{board}/versions", new { name = new string('x', 81) })).StatusCode);

        // A stale restore is a conflict; a restore brings the version back and keeps what it replaced.
        Assert.Equal(HttpStatusCode.Conflict,
            (await _client.PostAsJsonAsync($"{Url}/{board}/versions/1/restore", new { expectedVersion = 2 })).StatusCode);
        var restored = await _client.PostAsJsonAsync($"{Url}/{board}/versions/1/restore", new { expectedVersion = 5 });
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        Assert.Equal(6, (await restored.Content.ReadFromJsonAsync<Envelope<VersionNode>>())!.Data.Version);
        var reopened = (await _client.GetFromJsonAsync<Envelope<BoardNode>>($"{Url}/{board}"))!.Data;
        Assert.Equal((0, 0), (reopened.ItemCount, reopened.Document.GetProperty("items").GetArrayLength()));

        var before = (await VersionsAsync(board))[0];
        Assert.Equal((4L, "restore", 1L, 3), (before.Number, before.Source, before.RestoredFrom!.Value, before.ItemCount));
        var old = (await _client.GetFromJsonAsync<Envelope<VersionDetailNode>>($"{Url}/{board}/versions/4"))!.Data;
        Assert.Equal(3, old.Document.GetProperty("items").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{board}/versions/99")).StatusCode);

        // Naming and clearing a name.
        Assert.Equal(HttpStatusCode.OK, (await _client.PatchAsJsonAsync($"{Url}/{board}/versions/2", new { name = "Draft" })).StatusCode);
        Assert.Equal("Draft", (await VersionsAsync(board)).Single(v => v.Number == 2).Name);
        Assert.Equal(HttpStatusCode.OK, (await _client.PatchAsJsonAsync($"{Url}/{board}/versions/2", new { name = "" })).StatusCode);
        Assert.Null((await VersionsAsync(board)).Single(v => v.Number == 2).Name);

        // Deleting the board deletes its versions.
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Url}/{board}")).StatusCode);
        Assert.Equal(0, await CountVersionsAsync(board));
    }

    [Fact]
    public async Task Only_the_100_newest_unnamed_versions_are_kept()
    {
        await AuthAsync("wbh2");
        var board = await CreateAsync();
        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(board, Doc(1), 1)).StatusCode);
        await using (var conn = new NpgsqlConnection(_factory.ConnectionString))
        {
            await conn.OpenAsync();
            await using var insert = new NpgsqlCommand("""
                INSERT INTO whiteboards.wbd005_board_version (board_id, number, created_at, source, name, item_count, document)
                SELECT @b, n, now() - interval '1 day', 'edit', CASE WHEN n = 2 THEN 'Kept' END, 0, '{"version":1,"items":[]}'
                FROM generate_series(2, 106) n
                """, conn);
            insert.Parameters.AddWithValue("b", board);
            await insert.ExecuteNonQueryAsync();
        }

        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(board, Doc(2), 2)).StatusCode);

        var page = await VersionsAsync(board);
        Assert.Equal(100, page.Count);
        Assert.Equal(107, page[0].Number);
        Assert.Equal(101, await CountVersionsAsync(board));
        Assert.Equal("Kept", (await VersionsAsync(board, before: page[^1].Number)).Single().Name);
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<Guid> CreateAsync()
    {
        var response = await _client.PostAsJsonAsync(Url, new { name = "History" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<BoardNode>>())!.Data.Id;
    }

    private Task<HttpResponseMessage> SaveAsync(Guid id, string document, int version) =>
        _client.PutAsJsonAsync($"{Url}/{id}/content", new { document = JsonDocument.Parse(document).RootElement, version });

    private async Task<IReadOnlyList<EntryNode>> VersionsAsync(Guid id, long? before = null) =>
        (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<EntryNode>>>(
            $"{Url}/{id}/versions{(before is { } b ? $"?before={b}" : "")}"))!.Data;

    private async Task AgeVersionsAsync(Guid board, int minutes)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "UPDATE whiteboards.wbd005_board_version SET created_at = created_at - make_interval(mins => @m) WHERE board_id = @b", conn);
        cmd.Parameters.AddWithValue("m", minutes);
        cmd.Parameters.AddWithValue("b", board);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<long> CountVersionsAsync(Guid board)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM whiteboards.wbd005_board_version WHERE board_id = @b", conn);
        cmd.Parameters.AddWithValue("b", board);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private sealed record Envelope<T>(T Data);

    private sealed record BoardNode(Guid Id, int ItemCount, int Version, JsonElement Document);

    private sealed record VersionNode(int Version);

    private sealed record EntryNode(long Number, DateTimeOffset CreatedAt, string Source, long? RestoredFrom, string? Name, int ItemCount);

    private sealed record VersionDetailNode(long Number, JsonElement Document);
}
