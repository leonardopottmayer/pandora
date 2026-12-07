using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>The Projects query tools through the MCP server: the J5 goal query gives the same rows as over REST.</summary>
[Collection("Integration")]
public sealed class QueriesMcpTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string McpPath = "/api/mcp";
    private const string Url = "/api/v1/projects";
    private const string Goal = "type = Bug and state in category (proposed, in-progress) and assignee = @me and iteration = @current-sprint";

    private readonly HttpClient _user = factory.CreateClient();
    private readonly List<McpClient> _clients = [];

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, factory.ConnectionString, "query-agent@example.com", "query-agent");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
    }

    [Fact]
    public async Task Query_tools_save_and_run_the_goal_query_like_rest()
    {
        // The project and its items come over REST from the key's owner, so @me is the same user on both sides.
        Assert.True((await _user.PostAsJsonAsync(Url, new { key = "AGT", name = "Agent", template = "agile" })).IsSuccessStatusCode);
        var project = await DataAsync($"{Url}/AGT");
        var bug = project.GetProperty("types").EnumerateArray().Single(t => t.GetProperty("name").GetString() == "Bug").GetProperty("id").GetGuid();
        var me = (await DataAsync("/api/v1/identity/me")).GetProperty("id").GetGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var sprint = await PostAsync($"{Url}/AGT/iterations", new { name = "Sprint 1", startDate = today.AddDays(-1), endDate = today.AddDays(7) });
        var sprintId = sprint.GetProperty("id").GetGuid();
        await PostAsync($"{Url}/AGT/iterations/{sprintId}/start", new { });
        await PostAsync($"{Url}/AGT/items", new { itemTypeId = bug, title = "Mine", assigneeId = me, iterationId = sprintId, priority = 1 });
        await PostAsync($"{Url}/AGT/items", new { itemTypeId = bug, title = "Not mine", iterationId = sprintId });
        await PostAsync($"{Url}/AGT/items", new { itemTypeId = bug, title = "Backlog", assigneeId = me });

        var client = await ConnectAsync(await CreateKeyAsync());
        var parsed = await CallAsync(client, "projects_parse_query", new() { ["key"] = "AGT", ["text"] = Goal });
        var saved = await CallAsync(client, "projects_save_query", new()
        {
            ["key"] = "AGT", ["name"] = "My open bugs in the current sprint", ["text"] = Goal, ["isShared"] = true,
        });
        var list = await CallAsync(client, "projects_list_saved_queries", new() { ["key"] = "AGT" });
        var bySaved = await CallAsync(client, "projects_run_saved_query", new() { ["key"] = "AGT", ["queryId"] = saved.GetProperty("id").GetGuid() });
        var byText = await CallAsync(client, "projects_run_query", new() { ["key"] = "AGT", ["text"] = Goal });
        var byTree = await CallAsync(client, "projects_run_query", new() { ["key"] = "AGT", ["query"] = parsed.GetProperty("query") });
        var updated = await CallAsync(client, "projects_update_saved_query", new()
        {
            ["key"] = "AGT", ["queryId"] = saved.GetProperty("id").GetGuid(), ["name"] = "Open bugs", ["isShared"] = false,
        });
        var rest = await PostAsync($"{Url}/AGT/query", new { text = Goal });

        static string[] Keys(JsonElement result) => [.. result.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("key").GetString()!)];
        Assert.Equal(["AGT-1"], Keys(rest));
        Assert.Equal(Keys(rest), Keys(bySaved));
        Assert.Equal(Keys(rest), Keys(byText));
        Assert.Equal(Keys(rest), Keys(byTree));
        Assert.Equal(Goal, bySaved.GetProperty("text").GetString());
        Assert.Equal("My open bugs in the current sprint", Assert.Single(list.EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal("Open bugs", updated.GetProperty("name").GetString());
        Assert.Equal(Goal, (await PostAsync($"{Url}/AGT/query/format", new { query = updated.GetProperty("query") })).GetProperty("text").GetString());

        // The board takes a filter and style rules as query trees.
        var boards = await CallAsync(client, "projects_list_boards", new() { ["key"] = "AGT" });
        var boardId = boards.EnumerateArray().Single(b => b.GetProperty("name").GetString() == "Stories").GetProperty("id").GetGuid();
        var board = await CallAsync(client, "projects_update_board", new()
        {
            ["key"] = "AGT", ["boardId"] = boardId,
            ["filter"] = JsonSerializer.SerializeToElement(new { field = "assignee", op = "eq", value = "@me" }),
            ["styleRules"] = JsonSerializer.SerializeToElement(new[] { new { filter = new { field = "priority", op = "eq", value = 1 }, color = "#00AA00" } }),
        });
        var cards = board.GetProperty("cards").EnumerateArray().ToList();
        Assert.Equal(["AGT-1", "AGT-3"], cards.Select(c => c.GetProperty("key").GetString()).Order());
        Assert.Equal("#00AA00", cards.Single(c => c.GetProperty("key").GetString() == "AGT-1").GetProperty("styleColor").GetString());

        // A rename keeps the filter.
        board = await CallAsync(client, "projects_update_board", new() { ["key"] = "AGT", ["boardId"] = boardId, ["name"] = "Mine" });
        Assert.Equal(2, board.GetProperty("cards").GetArrayLength());

        Assert.True(await CallBoolAsync(client, "projects_delete_saved_query", new() { ["key"] = "AGT", ["queryId"] = saved.GetProperty("id").GetGuid() }));
        var error = await client.CallToolAsync("projects_run_query", new Dictionary<string, object?> { ["key"] = "AGT", ["text"] = "priority = high" });
        Assert.True(error.IsError);
    }

    private async Task<JsonElement> DataAsync(string url) =>
        (await _user.GetFromJsonAsync<JsonElement>(url)).GetProperty("data");

    private async Task<JsonElement> PostAsync(string url, object body)
    {
        var response = await _user.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
    }

    private static async Task<bool> CallBoolAsync(McpClient client, string tool, Dictionary<string, object?> arguments) =>
        (await CallAsync(client, tool, arguments)).GetBoolean();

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
