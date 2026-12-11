using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>An agent drawing on a whiteboard through the MCP server, with the SDK's own client.</summary>
[Collection("Integration")]
public sealed class WhiteboardsMcpTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private readonly HttpClient _user = factory.CreateClient();
    private readonly List<McpClient> _clients = [];

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, factory.ConnectionString, "wb-agent@example.com", "wb-agent");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
    }

    [Fact]
    public async Task An_agent_adds_changes_and_removes_items_and_can_take_it_back()
    {
        var client = await ConnectAsync();
        var board = await CallAsync(client, "whiteboards_create_board", new() { ["name"] = "Flow" });
        var boardId = board.GetProperty("id").GetGuid();

        var added = await CallAsync(client, "whiteboards_add_items", new()
        {
            ["boardId"] = boardId,
            ["items"] = Json("""
                [{"id":"start","type":"shape","x":0,"y":0,"w":160,"h":80,"data":{"shape":"flowchart.terminator","text":"Start"}},
                 {"id":"step","type":"sticky","x":300,"y":0,"w":200,"h":200,"data":{"text":"Do it"}},
                 {"type":"connector","data":{"from":{"item":"start"},"to":{"item":"step"},"label":"go"}}]
                """),
        });
        Assert.Equal(3, added.GetProperty("ids").GetArrayLength());

        await CallAsync(client, "whiteboards_update_items", new()
        {
            ["boardId"] = boardId, ["changes"] = Json("""[{"id":"step","x":400,"data":{"style":{"fill":"blue"}}}]"""),
        });
        var removed = await CallAsync(client, "whiteboards_delete_items", new() { ["boardId"] = boardId, ["ids"] = new[] { "start" } });
        Assert.Equal(2, removed.GetProperty("ids").GetArrayLength());

        var items = (await CallAsync(client, "whiteboards_get_board", new() { ["id"] = boardId })).GetProperty("document").GetProperty("items");
        var step = Assert.Single(items.EnumerateArray());
        Assert.Equal((400, "blue"), (step.GetProperty("x").GetInt32(), step.GetProperty("data").GetProperty("style").GetProperty("fill").GetString()));

        var bad = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["items"] = Json("""[{"type":"sticky","x":0,"y":0,"w":200,"h":200,"data":{"color":"red"}}]"""),
        });
        Assert.True(bad.IsError);
        Assert.Contains("data has no field color", ((TextContentBlock)bad.Content[0]).Text);

        // The first change kept the empty board as an agent version; restoring it takes everything back.
        var versions = await CallAsync(client, "whiteboards_list_versions", new() { ["boardId"] = boardId });
        var agent = Assert.Single(versions.EnumerateArray());
        Assert.Equal(("agent", 0), (agent.GetProperty("source").GetString(), agent.GetProperty("itemCount").GetInt32()));
        await CallAsync(client, "whiteboards_restore_version", new() { ["boardId"] = boardId, ["number"] = agent.GetProperty("number").GetInt64() });
        Assert.Equal(0, (await CallAsync(client, "whiteboards_get_board", new() { ["id"] = boardId })).GetProperty("itemCount").GetInt32());

        var guide = await client.CallToolAsync("pandora_guide", new Dictionary<string, object?> { ["topic"] = "whiteboards" });
        Assert.Contains("## Item types", ((TextContentBlock)guide.Content[0]).Text);
    }

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement.Clone();

    private static async Task<JsonElement> CallAsync(McpClient client, string tool, Dictionary<string, object?> args)
    {
        var result = await client.CallToolAsync(tool, args);
        Assert.False(result.IsError == true, result.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text);
        return result.StructuredContent!.Value;
    }

    private async Task<McpClient> ConnectAsync()
    {
        var response = await _user.PostAsJsonAsync("/api/v1/identity/api-keys",
            new { name = "Agent", kind = "agent", access = "full", permissions = Array.Empty<string>() });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var key = body.RootElement.GetProperty("data").GetProperty("secret").GetString()!;

        var http = factory.CreateClient();
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress!, "/api/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["X-Api-Key"] = key },
        }, http);
        var client = await McpClient.CreateAsync(transport);
        _clients.Add(client);
        return client;
    }
}
