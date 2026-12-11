using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>The user's templates end to end: save a board as one, list, start a board from it, rename, delete.</summary>
[Collection("Integration")]
public sealed class WhiteboardsTemplatesTests : IAsyncLifetime
{
    private const string Boards = "/api/v1/whiteboards/boards";
    private const string Templates = "/api/v1/whiteboards/templates";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WhiteboardsTemplatesTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private const string Sticky =
        """{"version":1,"items":[{"id":"a","type":"sticky","x":0,"y":0,"w":200,"h":200,"rotation":0,"z":1,"data":{}}]}""";

    [Fact]
    public async Task A_board_saved_as_a_template_starts_new_boards()
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "wb-templates1@example.com", "wb-templates1");
        var board = await ReadAsync<BoardNode>(await _client.PostAsJsonAsync(Boards, new { name = "Retro" }));
        (await _client.PutAsJsonAsync($"{Boards}/{board.Id}/content",
            new { document = JsonDocument.Parse(Sticky).RootElement, version = board.Version })).EnsureSuccessStatusCode();

        var template = await ReadAsync<TemplateNode>(await _client.PostAsJsonAsync($"{Boards}/{board.Id}/save-as-template", new { }));
        Assert.Equal(("Retro", 1), (template.Name, template.ItemCount));
        var listed = Assert.Single((await _client.GetFromJsonAsync<Envelope<List<TemplateNode>>>(Templates))!.Data);
        Assert.Equal("sticky", listed.Document.GetProperty("items")[0].GetProperty("type").GetString());

        var fromTemplate = await ReadAsync<BoardNode>(await _client.PostAsJsonAsync(Boards, new { name = "Retro 2", templateId = template.Id }));
        Assert.Equal(1, fromTemplate.ItemCount);
        Assert.Equal(1, fromTemplate.Document.GetProperty("items").GetArrayLength());

        Assert.Equal("Team retro",
            (await ReadAsync<TemplateNode>(await _client.PutAsJsonAsync($"{Templates}/{template.Id}", new { name = "Team retro" }))).Name);

        var other = _factory.CreateClient();
        await IdentityHelper.AuthenticateAsync(other, _factory.ConnectionString, "wb-templates2@example.com", "wb-templates2");
        Assert.Empty((await other.GetFromJsonAsync<Envelope<List<TemplateNode>>>(Templates))!.Data);
        Assert.Equal(HttpStatusCode.NotFound,
            (await other.PostAsJsonAsync(Boards, new { name = "Copy", templateId = template.Id })).StatusCode);

        (await _client.DeleteAsync($"{Templates}/{template.Id}")).EnsureSuccessStatusCode();
        Assert.Empty((await _client.GetFromJsonAsync<Envelope<List<TemplateNode>>>(Templates))!.Data);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"{Boards}/{fromTemplate.Id}")).StatusCode);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private sealed record Envelope<T>(T Data);
    private sealed record BoardNode(Guid Id, int ItemCount, int Version, JsonElement Document);
    private sealed record TemplateNode(Guid Id, string Name, int ItemCount, JsonElement Document);
}
