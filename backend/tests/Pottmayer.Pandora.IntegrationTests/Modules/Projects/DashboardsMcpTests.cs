using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>Dashboards and the roadmap over REST and through MCP: the J6 goal dashboard read as numbers by an agent.</summary>
[Collection("Integration")]
public sealed class DashboardsMcpTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string McpPath = "/api/mcp";
    private const string Url = "/api/v1/projects";

    private readonly HttpClient _user = factory.CreateClient();
    private readonly List<McpClient> _clients = [];

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, factory.ConnectionString, "dashboard-agent@example.com", "dashboard-agent");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
    }

    [Fact]
    public async Task A_dashboard_holds_reports_and_query_widgets_and_an_agent_reads_its_numbers()
    {
        Assert.True((await _user.PostAsJsonAsync(Url, new { key = "DSH", name = "Dashboards", template = "agile" })).IsSuccessStatusCode);
        var project = await DataAsync($"{Url}/DSH");
        var types = project.GetProperty("types").EnumerateArray().ToList();
        Guid Type(string name) => types.Single(t => t.GetProperty("name").GetString() == name).GetProperty("id").GetGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var sprint = await PostAsync($"{Url}/DSH/iterations", new { name = "Sprint 1", startDate = today.AddDays(-1), endDate = today.AddDays(7) });
        var sprintId = sprint.GetProperty("id").GetGuid();
        await PostAsync($"{Url}/DSH/iterations/{sprintId}/start", new { });
        await PostAsync($"{Url}/DSH/items", new { itemTypeId = Type("Bug"), title = "Login fails", storyPoints = 2, iterationId = sprintId });
        var epic = await PostAsync($"{Url}/DSH/items", new { itemTypeId = Type("Epic"), title = "Checkout", startDate = today, targetDate = today.AddDays(30) });
        var next = await PostAsync($"{Url}/DSH/items", new { itemTypeId = Type("Epic"), title = "Payments", targetDate = today.AddDays(60) });
        await PostAsync($"{Url}/DSH/items", new { itemTypeId = Type("Epic"), title = "Someday" });
        await PostAsync($"{Url}/items/{epic.GetProperty("key").GetString()}/links", new { kind = "predecessor", targetKey = next.GetProperty("key").GetString() });
        var personal = await PostAsync($"{Url}/DSH/queries", new { name = "Bugs", query = new { filter = new { field = "type", op = "eq", value = "Bug" } }, isShared = false });

        var client = await ConnectAsync(await CreateKeyAsync());
        var widgets = new object[]
        {
            new { kind = "burndown", title = "Burndown", x = 0, y = 0, w = 6, h = 3, config = new { current = true } },
            new { kind = "velocity", x = 6, y = 0, w = 6, h = 3, config = new { count = 3 } },
            new { kind = "query-chart", x = 0, y = 3, w = 6, h = 3, config = new { savedQueryId = personal.GetProperty("id").GetGuid(), chart = "pie", groupBy = "state" } },
            new { kind = "query-count", x = 6, y = 3, w = 3, h = 2, config = new { savedQueryId = personal.GetProperty("id").GetGuid() } },
        };
        var created = await CallAsync(client, "projects_create_dashboard", new()
        {
            ["key"] = "DSH", ["name"] = "Sprint", ["widgets"] = JsonSerializer.SerializeToElement(widgets),
        });
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal(4, created.GetProperty("widgets").GetArrayLength());

        var read = await CallAsync(client, "projects_get_dashboard", new() { ["key"] = "DSH", ["dashboardId"] = id });
        var data = read.GetProperty("widgets").EnumerateArray().ToList();
        Assert.All(data, w => Assert.Equal(JsonValueKind.Null, w.GetProperty("error").ValueKind));
        Assert.Equal(JsonNumbers.Normalized(await DataAsync($"{Url}/DSH/reports/burndown?current=true")), JsonNumbers.Normalized(data[0].GetProperty("data")));
        Assert.Equal(1, data[3].GetProperty("data").GetProperty("total").GetInt32());

        // A chart built from a saved query follows the items.
        await PostAsync($"{Url}/DSH/items", new { itemTypeId = Type("Bug"), title = "Another bug" });
        read = await CallAsync(client, "projects_get_dashboard", new() { ["key"] = "DSH", ["dashboardId"] = id });
        Assert.Equal(2m, read.GetProperty("widgets")[2].GetProperty("data").GetProperty("total").GetDecimal());

        // Sharing needs shared saved queries; REST names the widget.
        var share = await _user.PutAsJsonAsync($"{Url}/DSH/dashboards/{id}", new { name = "Sprint", isShared = true, widgets });
        Assert.Equal(HttpStatusCode.BadRequest, share.StatusCode);
        Assert.Contains("Dashboards.InvalidWidget", await share.Content.ReadAsStringAsync());

        var renamed = await CallAsync(client, "projects_update_dashboard", new() { ["key"] = "DSH", ["dashboardId"] = id, ["name"] = "Team" });
        Assert.Equal(("Team", 4), (renamed.GetProperty("name").GetString(), renamed.GetProperty("widgets").GetArrayLength()));
        var copy = await PostAsync($"{Url}/DSH/dashboards/{id}/duplicate", new { });
        Assert.Equal("Team (copy)", copy.GetProperty("name").GetString());
        var list = await CallAsync(client, "projects_list_dashboards", new() { ["key"] = "DSH" });
        Assert.Equal(2, list.GetArrayLength());
        Assert.Equal(HttpStatusCode.Conflict, (await _user.PostAsJsonAsync($"{Url}/DSH/dashboards", new { name = "team", isShared = false })).StatusCode);

        // Roadmap: the epics with dates, the dependency, and the dateless one apart.
        var roadmap = await CallAsync(client, "projects_get_roadmap", new() { ["key"] = "DSH" });
        Assert.Equal(JsonNumbers.Normalized(await DataAsync($"{Url}/DSH/roadmap")), JsonNumbers.Normalized(roadmap));
        var items = roadmap.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(["Checkout", "Payments", "Someday"], items.Select(i => i.GetProperty("title").GetString()));
        Assert.Equal(today.AddDays(60).ToString("yyyy-MM-dd"), items[1].GetProperty("endDate").GetString());
        var dependency = Assert.Single(roadmap.GetProperty("dependencies").EnumerateArray());
        Assert.Equal(epic.GetProperty("id").GetGuid(), dependency.GetProperty("fromItemId").GetGuid());

        Assert.True((await CallAsync(client, "projects_delete_dashboard", new() { ["key"] = "DSH", ["dashboardId"] = id })).GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await _user.GetAsync($"{Url}/DSH/dashboards/{id}")).StatusCode);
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
