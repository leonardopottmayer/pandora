using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>The Projects process editor through the MCP server, with the SDK's own client.</summary>
[Collection("Integration")]
public sealed class ProcessMcpTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string McpPath = "/api/mcp";

    private readonly HttpClient _user = factory.CreateClient();
    private readonly List<McpClient> _clients = [];

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, factory.ConnectionString, "proc-agent@example.com", "proc-agent");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
    }

    [Fact]
    public async Task Process_tools_build_a_type_with_a_workflow()
    {
        var client = await ConnectAsync(await CreateKeyAsync());
        await client.CallToolAsync("projects_create_project", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["name"] = "Agent", ["template"] = "basic",
        });
        var project = (await client.CallToolAsync("projects_get_project", new Dictionary<string, object?> { ["key"] = "AGT" })).StructuredContent!.Value;
        var issues = project.GetProperty("levels").EnumerateArray().Single(l => l.GetProperty("kind").GetString() == "requirement");

        var created = await client.CallToolAsync("projects_create_type", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["backlogLevelId"] = issues.GetProperty("id").GetGuid(), ["name"] = "Spike", ["color"] = "#722ED1",
        });
        Assert.NotEqual(true, created.IsError);
        var spike = created.StructuredContent!.Value;
        var typeId = spike.GetProperty("id").GetGuid();
        Guid State(JsonElement type, string name) =>
            type.GetProperty("states").EnumerateArray().Single(s => s.GetProperty("name").GetString() == name).GetProperty("id").GetGuid();

        var renamed = (await client.CallToolAsync("projects_update_type", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["typeId"] = typeId, ["name"] = "Research spike",
        })).StructuredContent!.Value;
        var withTransitions = await client.CallToolAsync("projects_set_transitions", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["typeId"] = typeId,
            ["transitions"] = new[]
            {
                new { fromStateId = State(spike, "New"), toStateId = State(spike, "Closed"), reasons = new[] { "Answered" } },
            },
        });
        var badCategory = await client.CallToolAsync("projects_add_state", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["typeId"] = typeId, ["name"] = "Later", ["color"] = "#000000", ["category"] = "someday",
        });

        // Only the name changed; the color stayed.
        Assert.Equal("Research spike", renamed.GetProperty("name").GetString());
        Assert.Equal("#722ED1", renamed.GetProperty("color").GetString());
        Assert.NotEqual(true, withTransitions.IsError);
        Assert.Equal("Answered", withTransitions.StructuredContent!.Value.GetProperty("transitions")[0].GetProperty("reasons")[0].GetString());
        Assert.True(badCategory.IsError);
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
