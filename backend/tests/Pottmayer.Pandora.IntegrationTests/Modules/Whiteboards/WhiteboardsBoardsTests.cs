using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>The boards endpoints end to end: create, list, open, rename, archive, save and delete.</summary>
[Collection("Integration")]
public sealed class WhiteboardsBoardsTests : IAsyncLifetime
{
    private const string Url = "/api/v1/whiteboards/boards";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WhiteboardsBoardsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private const string Sticky =
        """{"version":1,"items":[{"id":"a","type":"sticky","x":0,"y":0,"w":200,"h":200,"rotation":0,"z":1,"data":{"style":{"fill":"yellow"}}}]}""";

    [Fact]
    public async Task A_board_is_created_saved_reopened_and_listed()
    {
        await AuthAsync("wb-boards1");

        var created = await CreateAsync("  Plan  ");
        Assert.Equal("Plan", created.Name);
        Assert.Equal(0, created.Document.GetProperty("items").GetArrayLength());

        var saved = await SaveAsync(created.Id, Sticky, created.Version);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var version = (await saved.Content.ReadFromJsonAsync<Envelope<VersionNode>>())!.Data.Version;
        Assert.Equal(created.Version + 1, version);

        // A save from the version it replaced lost the race.
        Assert.Equal(HttpStatusCode.Conflict, (await SaveAsync(created.Id, Sticky, created.Version)).StatusCode);

        var opened = (await _client.GetFromJsonAsync<Envelope<BoardNode>>($"{Url}/{created.Id}"))!.Data;
        Assert.Equal(version, opened.Version);
        Assert.Equal(1, opened.ItemCount);
        Assert.Equal("sticky", opened.Document.GetProperty("items")[0].GetProperty("type").GetString());

        var list = (await _client.GetFromJsonAsync<Envelope<List<BoardNode>>>(Url))!.Data;
        Assert.Equal(created.Id, Assert.Single(list).Id);
    }

    [Fact]
    public async Task An_invalid_document_or_name_is_refused()
    {
        await AuthAsync("wb-boards2");
        var board = await CreateAsync("Plan");

        var bad = await SaveAsync(board.Id, """{"version":1,"items":[{"id":"a","type":"kanban","z":1,"data":{}}]}""", board.Version);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bad.StatusCode);
        Assert.Contains("type must be", await bad.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.PostAsJsonAsync(Url, new { name = " " })).StatusCode);
    }

    [Fact]
    public async Task Rename_archive_and_delete_and_another_user_sees_nothing()
    {
        await AuthAsync("wb-boards3");
        var board = await CreateAsync("Plan");

        Assert.Equal("Roadmap", (await (await _client.PutAsJsonAsync($"{Url}/{board.Id}", new { name = "Roadmap" }))
            .Content.ReadFromJsonAsync<Envelope<BoardNode>>())!.Data.Name);
        (await _client.PostAsync($"{Url}/{board.Id}/archive", null)).EnsureSuccessStatusCode();
        Assert.Empty((await _client.GetFromJsonAsync<Envelope<List<BoardNode>>>(Url))!.Data);
        Assert.Single((await _client.GetFromJsonAsync<Envelope<List<BoardNode>>>($"{Url}?archived=true"))!.Data);

        var other = _factory.CreateClient();
        await IdentityHelper.AuthenticateAsync(other, _factory.ConnectionString, "wb-boards4@example.com", "wb-boards4");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"{Url}/{board.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"{Url}/{board.Id}")).StatusCode);

        (await _client.DeleteAsync($"{Url}/{board.Id}")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{board.Id}")).StatusCode);
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<BoardNode> CreateAsync(string name)
    {
        var response = await _client.PostAsJsonAsync(Url, new { name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<BoardNode>>())!.Data;
    }

    private Task<HttpResponseMessage> SaveAsync(Guid id, string document, int version) =>
        _client.PutAsJsonAsync($"{Url}/{id}/content", new { document = JsonDocument.Parse(document).RootElement, version });

    private sealed record Envelope<T>(T Data);
    private sealed record BoardNode(Guid Id, string Name, int ItemCount, int Version, JsonElement Document);
    private sealed record VersionNode(int Version);
}
