using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>The Projects planning tools (backlogs, ranks, iterations, sprints) through the MCP server.</summary>
[Collection("Integration")]
public sealed class PlanningMcpTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string McpPath = "/api/mcp";

    private readonly HttpClient _user = factory.CreateClient();
    private readonly List<McpClient> _clients = [];

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, factory.ConnectionString, "plan-agent@example.com", "plan-agent");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
    }

    [Fact]
    public async Task Planning_tools_rank_plan_and_close_a_sprint()
    {
        var client = await ConnectAsync(await CreateKeyAsync());
        await CallAsync(client, "projects_create_project", new() { ["key"] = "AGT", ["name"] = "Agent", ["template"] = "agile" });
        var project = await CallAsync(client, "projects_get_project", new() { ["key"] = "AGT" });
        var storyType = project.GetProperty("types").EnumerateArray().Single(t => t.GetProperty("name").GetString() == "User Story");
        var level = project.GetProperty("levels").EnumerateArray().Single(l => l.GetProperty("kind").GetString() == "requirement");
        var levelId = level.GetProperty("id").GetGuid();

        var year = await CallAsync(client, "projects_create_iteration", new() { ["key"] = "AGT", ["name"] = "2026" });
        var sprint = await CallAsync(client, "projects_create_iteration", new()
        {
            ["key"] = "AGT", ["name"] = "Sprint 1", ["parentId"] = year.GetProperty("id").GetGuid(),
            ["startDate"] = "2026-12-07", ["endDate"] = "2026-12-18",
        });
        var sprintId = sprint.GetProperty("id").GetGuid();
        var next = await CallAsync(client, "projects_create_iteration", new() { ["key"] = "AGT", ["name"] = "Sprint 2", ["startDate"] = "2026-12-21", ["endDate"] = "2027-01-01" });
        var nextId = next.GetProperty("id").GetGuid();
        var updated = await CallAsync(client, "projects_update_iteration", new()
        {
            ["key"] = "AGT", ["iterationId"] = sprintId, ["goal"] = "Agents plan too", ["daysOff"] = new[] { "2026-12-09" },
        });
        var moved = await CallAsync(client, "projects_move_iteration", new() { ["key"] = "AGT", ["iterationId"] = nextId, ["position"] = 0 });

        var first = await CallAsync(client, "projects_create_item", new()
        {
            ["projectKey"] = "AGT", ["itemTypeId"] = storyType.GetProperty("id").GetGuid(), ["title"] = "First", ["remainingWork"] = 4,
            ["iterationId"] = sprintId,
        });
        var second = await CallAsync(client, "projects_create_item", new()
        {
            ["projectKey"] = "AGT", ["itemTypeId"] = storyType.GetProperty("id").GetGuid(), ["title"] = "Second",
        });
        await CallAsync(client, "projects_rank_item", new() { ["itemKey"] = second.GetProperty("key").GetString(), ["beforeKey"] = first.GetProperty("key").GetString() });
        var backlog = await CallAsync(client, "projects_get_backlog", new() { ["key"] = "AGT", ["levelId"] = levelId });
        var planned = await CallAsync(client, "projects_update_item", new() { ["itemKey"] = second.GetProperty("key").GetString(), ["iterationId"] = sprintId });

        var members = await _user.GetFromJsonAsync<JsonElement>("/api/v1/projects/AGT/members");
        var me = members.GetProperty("data")[0].GetProperty("userId").GetGuid();
        var capacity = await CallAsync(client, "projects_set_capacity", new()
        {
            ["key"] = "AGT", ["iterationId"] = sprintId, ["capacity"] = new[] { new { userId = me, hoursPerDay = 5, daysOff = Array.Empty<string>() } },
        });
        var started = await CallAsync(client, "projects_start_sprint", new() { ["key"] = "AGT", ["iterationId"] = sprintId });
        var boards = await CallAsync(client, "projects_list_boards", new() { ["key"] = "AGT" });
        var sprintBoardId = boards.EnumerateArray().Single(b => b.GetProperty("kind").GetString() == "sprint").GetProperty("id").GetGuid();
        var board = await CallAsync(client, "projects_get_board", new() { ["key"] = "AGT", ["boardId"] = sprintBoardId, ["iterationId"] = sprintId });
        var read = await CallAsync(client, "projects_get_sprint", new() { ["key"] = "AGT", ["iterationId"] = sprintId });
        var closed = await CallAsync(client, "projects_close_sprint", new() { ["key"] = "AGT", ["iterationId"] = sprintId, ["moveTo"] = nextId });
        var tree = await CallAsync(client, "projects_list_iterations", new() { ["key"] = "AGT" });
        var deleted = await CallAsync(client, "projects_delete_iteration", new() { ["key"] = "AGT", ["iterationId"] = nextId });

        Assert.Equal("Agents plan too", updated.GetProperty("goal").GetString());
        Assert.Equal("Sprint 1", updated.GetProperty("name").GetString());
        Assert.Equal("Sprint 2", moved[0].GetProperty("name").GetString());
        Assert.Equal(["Second", "First"], backlog.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("title").GetString()));
        Assert.Equal(sprintId, planned.GetProperty("iterationId").GetGuid());
        Assert.Equal(45m, capacity.GetProperty("totalCapacityHours").GetDecimal());
        Assert.Equal("active", started.GetProperty("state").GetString());
        Assert.Equal(2, board.GetProperty("cards").GetArrayLength());
        Assert.Equal(4m, read.GetProperty("totalRemainingWork").GetDecimal());
        Assert.Equal(2, closed.GetProperty("moved").GetInt32());
        Assert.Equal("closed", tree.EnumerateArray().Single(n => n.GetProperty("name").GetString() == "2026")
            .GetProperty("children")[0].GetProperty("state").GetString());
        Assert.True(deleted.GetBoolean());
    }

    private static async Task<JsonElement> CallAsync(McpClient client, string tool, Dictionary<string, object?> arguments)
    {
        var result = await client.CallToolAsync(tool, arguments);
        Assert.True(result.IsError != true, $"{tool}: {JsonSerializer.Serialize(result.Content)}");
        var content = result.StructuredContent!.Value;
        // Tools that return a list or a value wrap it in "result".
        return content.ValueKind == JsonValueKind.Object && content.TryGetProperty("result", out var wrapped) ? wrapped : content;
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
