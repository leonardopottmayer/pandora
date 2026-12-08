using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>The Projects boards through the MCP server, with the SDK's own client.</summary>
[Collection("Integration")]
public sealed class BoardsMcpTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string McpPath = "/api/mcp";

    private readonly HttpClient _user = factory.CreateClient();
    private readonly List<McpClient> _clients = [];

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, factory.ConnectionString, "board-agent@example.com", "board-agent");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
    }

    [Fact]
    public async Task Update_project_gives_a_new_key_and_the_old_item_keys_still_resolve()
    {
        var client = await ConnectAsync(await CreateKeyAsync());
        await client.CallToolAsync("projects_create_project", new Dictionary<string, object?>
        {
            ["key"] = "OLDK", ["name"] = "Agent", ["template"] = "basic",
        });
        var project = (await client.CallToolAsync("projects_get_project", new Dictionary<string, object?> { ["key"] = "OLDK" })).StructuredContent!.Value;
        var issue = project.GetProperty("types").EnumerateArray().Single(t => t.GetProperty("name").GetString() == "Issue");
        await client.CallToolAsync("projects_create_item", new Dictionary<string, object?>
        {
            ["projectKey"] = "OLDK", ["itemTypeId"] = issue.GetProperty("id").GetGuid(), ["title"] = "Keep me",
        });

        var updated = (await client.CallToolAsync("projects_update_project", new Dictionary<string, object?>
        {
            ["key"] = "OLDK", ["name"] = "Agent", ["newKey"] = "NEWK",
        })).StructuredContent!.Value;
        Assert.Equal("NEWK", updated.GetProperty("key").GetString());
        Assert.Equal("OLDK", updated.GetProperty("previousKeys")[0].GetString());

        var item = (await client.CallToolAsync("projects_get_item", new Dictionary<string, object?> { ["itemKey"] = "OLDK-1" })).StructuredContent!.Value;
        Assert.Equal("NEWK-1", item.GetProperty("key").GetString());
    }

    [Fact]
    public async Task Board_tools_shape_a_board_and_move_a_card()
    {
        var client = await ConnectAsync(await CreateKeyAsync());
        await client.CallToolAsync("projects_create_project", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["name"] = "Agent", ["template"] = "basic",
        });
        var project = (await client.CallToolAsync("projects_get_project", new Dictionary<string, object?> { ["key"] = "AGT" })).StructuredContent!.Value;
        var issue = project.GetProperty("types").EnumerateArray().Single(t => t.GetProperty("name").GetString() == "Issue");
        var item = (await client.CallToolAsync("projects_create_item", new Dictionary<string, object?>
        {
            ["projectKey"] = "AGT", ["itemTypeId"] = issue.GetProperty("id").GetGuid(), ["title"] = "Try boards",
        })).StructuredContent!.Value;

        var boards = (await client.CallToolAsync("projects_list_boards", new Dictionary<string, object?> { ["key"] = "AGT" })).StructuredContent!.Value;
        var boardId = boards.EnumerateArray().Single(b => b.GetProperty("name").GetString() == "Issues").GetProperty("id").GetGuid();
        var lane = await client.CallToolAsync("projects_add_lane", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["boardId"] = boardId, ["name"] = "Expedite",
        });
        var renamed = await client.CallToolAsync("projects_update_board", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["boardId"] = boardId, ["cardFields"] = new[] { "id", "storyPoints" },
        });
        var board = (await client.CallToolAsync("projects_get_board", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["boardId"] = boardId,
        })).StructuredContent!.Value;
        var doing = board.GetProperty("columns").EnumerateArray().Single(c => c.GetProperty("name").GetString() == "Doing").GetProperty("id").GetGuid();
        var moved = await client.CallToolAsync("projects_move_card", new Dictionary<string, object?>
        {
            ["itemKey"] = item.GetProperty("key").GetString(), ["boardId"] = boardId, ["columnId"] = doing,
        });
        var deleteDefault = await client.CallToolAsync("projects_delete_board", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["boardId"] = boardId,
        });

        Assert.NotEqual(true, lane.IsError);
        Assert.Equal(2, lane.StructuredContent!.Value.GetProperty("lanes").GetArrayLength());
        // Only the card fields changed; the name stayed.
        Assert.Equal("Issues", renamed.StructuredContent!.Value.GetProperty("name").GetString());
        Assert.Equal(["id", "storyPoints"], renamed.StructuredContent!.Value.GetProperty("cardFields").EnumerateArray().Select(f => f.GetString()));
        Assert.NotEqual(true, moved.IsError);
        Assert.Equal(doing, moved.StructuredContent!.Value.GetProperty("columnId").GetGuid());
        Assert.Equal(2, moved.StructuredContent!.Value.GetProperty("version").GetInt32());
        Assert.True(deleteDefault.IsError);
    }

    private async Task<string> CreateKeyAsync()
    {
        var response = await _user.PostAsJsonAsync("/api/v1/identity/api-keys",
            new { name = "Agent", kind = "agent", access = "full", permissions = Array.Empty<string>() });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("data").GetProperty("secret").GetString()!;
    }

    private async Task<McpClient> ConnectAsync(string key)
    {
        var http = factory.CreateClient();
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress!, McpPath),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["X-Api-Key"] = key },
        }, http);
        var client = await McpClient.CreateAsync(transport);
        _clients.Add(client);
        return client;
    }
}
