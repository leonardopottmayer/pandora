using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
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

    private sealed record SummaryNode(Guid Id, string Name, bool Archived, int ItemCount, DateTimeOffset? UpdatedAt);

    private sealed record VersionNode(int Version);
}
