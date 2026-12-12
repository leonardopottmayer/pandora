using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>The Projects reports over REST and through MCP: replayed from the history, the same numbers on both sides.</summary>
[Collection("Integration")]
public sealed class ReportsMcpTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string McpPath = "/api/mcp";
    private const string Url = "/api/v1/projects";

    private readonly HttpClient _user = factory.CreateClient();
    private readonly List<McpClient> _clients = [];

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, factory.ConnectionString, "report-agent@example.com", "report-agent");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
    }

    [Fact]
    public async Task Reports_give_the_same_numbers_over_rest_and_mcp()
    {
        Assert.True((await _user.PostAsJsonAsync(Url, new { key = "RPT", name = "Reports", template = "agile" })).IsSuccessStatusCode);
        var project = await DataAsync($"{Url}/RPT");
        var story = project.GetProperty("types").EnumerateArray().Single(t => t.GetProperty("name").GetString() == "User Story");
        var closedState = story.GetProperty("states").EnumerateArray().Single(s => s.GetProperty("name").GetString() == "Closed").GetProperty("id").GetGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var sprint = await PostAsync($"{Url}/RPT/iterations", new { name = "Sprint 1", startDate = today.AddDays(-1), endDate = today.AddDays(7) });
        var sprintId = sprint.GetProperty("id").GetGuid();
        await PostAsync($"{Url}/RPT/iterations/{sprintId}/start", new { });
        await PostAsync($"{Url}/RPT/items", new { itemTypeId = story.GetProperty("id").GetGuid(), title = "Open", storyPoints = 5, iterationId = sprintId });
        var done = await PostAsync($"{Url}/RPT/items", new { itemTypeId = story.GetProperty("id").GetGuid(), title = "Done", storyPoints = 3, iterationId = sprintId });
        await PostAsync($"{Url}/RPT/items/bulk", new { itemKeys = new[] { done.GetProperty("key").GetString() }, changes = new { stateId = closedState } });

        var client = await ConnectAsync(await CreateKeyAsync());

        // Burndown: both items are in the sprint today, the closed one is completed.
        var rest = await DataAsync($"{Url}/RPT/reports/burndown?iterationId={sprintId}");
        var mcp = await CallAsync(client, "projects_get_burndown", new() { ["key"] = "RPT", ["iterationId"] = sprintId });
        Assert.Equal(JsonNumbers.Normalized(rest), JsonNumbers.Normalized(mcp));
        // Today in the caller's zone is the last day with numbers.
        var day = rest.GetProperty("days").EnumerateArray().Last(d => d.GetProperty("scope").ValueKind != JsonValueKind.Null);
        Assert.Equal((8m, 3m, 5m), (day.GetProperty("scope").Dec(), day.GetProperty("completed").Dec(), day.GetProperty("remaining").Dec()));
        Assert.Equal(JsonValueKind.Null, rest.GetProperty("days").EnumerateArray().Last().GetProperty("scope").ValueKind);

        // A query chart over the sprint's items, by state.
        var chart = await CallAsync(client, "projects_run_query_chart", new()
        {
            ["key"] = "RPT", ["chart"] = "bar", ["text"] = "iteration = @current-sprint", ["groupBy"] = "state", ["aggregate"] = "sum:storyPoints",
        });
        var restChart = await PostAsync($"{Url}/RPT/reports/query-chart",
            new { chart = "bar", text = "iteration = @current-sprint", groupBy = "state", aggregate = "sum:storyPoints" });
        Assert.Equal(JsonNumbers.Normalized(restChart), JsonNumbers.Normalized(chart));
        Assert.Equal(8m, chart.GetProperty("total").GetDecimal());
        Assert.Equal(2, chart.GetProperty("series").GetArrayLength());

        // Closing the sprint moves the open item out; velocity counts what was completed.
        await CallAsync(client, "projects_close_sprint", new() { ["key"] = "RPT", ["iterationId"] = sprintId });
        var velocity = await CallAsync(client, "projects_get_velocity", new() { ["key"] = "RPT" });
        Assert.Equal(JsonNumbers.Normalized(await DataAsync($"{Url}/RPT/reports/velocity")), JsonNumbers.Normalized(velocity));
        Assert.Equal(3m, Assert.Single(velocity.GetProperty("sprints").EnumerateArray()).GetProperty("completed").GetDecimal());

        var flow = await CallAsync(client, "projects_get_cumulative_flow", new() { ["key"] = "RPT" });
        var last = flow.GetProperty("days").EnumerateArray().Last();
        Assert.Equal((1, 1), (last.GetProperty("proposed").GetInt32(), last.GetProperty("completed").GetInt32()));

        var lead = await CallAsync(client, "projects_get_lead_cycle_time", new() { ["key"] = "RPT" });
        Assert.Equal(done.GetProperty("key").GetString(), Assert.Single(lead.GetProperty("items").EnumerateArray()).GetProperty("key").GetString());

        var trend = await CallAsync(client, "projects_get_trend", new() { ["key"] = "RPT", ["text"] = "type = \"User Story\"" });
        Assert.Equal(2, trend.GetProperty("weeks").EnumerateArray().Sum(w => w.GetProperty("opened").GetInt32()));

        // Errors are 422 over REST and tool errors through MCP.
        Assert.Equal(HttpStatusCode.BadRequest, (await _user.GetAsync($"{Url}/RPT/reports/velocity?metric=weight")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _user.GetAsync($"{Url}/RPT/reports/burndown")).StatusCode);
        Assert.True((await client.CallToolAsync("projects_run_query_chart", new Dictionary<string, object?>
        {
            ["key"] = "RPT", ["chart"] = "radar", ["text"] = "type = Bug",
        })).IsError);
    }

    private async Task<JsonElement> DataAsync(string url) =>
        (await _user.GetFromJsonAsync<JsonElement>(url)).GetProperty("data");

    private async Task<JsonElement> PostAsync(string url, object body)
    {
        var response = await _user.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
    }

    private static async Task<JsonElement> CallAsync(McpClient client, string tool, Dictionary<string, object?> arguments)
    {
        var result = await client.CallToolAsync(tool, arguments);
        Assert.True(result.IsError != true, $"{tool}: {JsonSerializer.Serialize(result.Content)}");
        var content = result.StructuredContent!.Value;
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
