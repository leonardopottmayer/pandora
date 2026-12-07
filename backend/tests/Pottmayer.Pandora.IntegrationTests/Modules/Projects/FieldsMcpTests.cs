using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>The custom field MCP tools, through the SDK's own client (helpers as in McpServerTests).</summary>
[Collection("Integration")]
public sealed class FieldsMcpTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string McpPath = "/api/mcp";

    private readonly HttpClient _user = factory.CreateClient();
    private readonly List<McpClient> _clients = [];

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, factory.ConnectionString, "alice@example.com", "alice");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
    }

    [Fact]
    public async Task An_agent_creates_a_field_puts_it_on_a_type_and_fills_it_on_an_item()
    {
        var client = await ConnectAsync(await CreateKeyAsync());
        await client.CallToolAsync("projects_create_project", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["name"] = "Agent", ["template"] = "basic",
        });
        var project = await client.CallToolAsync("projects_get_project", new Dictionary<string, object?> { ["key"] = "AGT" });
        var taskType = project.StructuredContent!.Value.GetProperty("types").EnumerateArray()
            .Single(t => t.GetProperty("name").GetString() == "Task").GetProperty("id").GetGuid();

        var field = await client.CallToolAsync("projects_create_field", new Dictionary<string, object?>
        {
            ["projectKey"] = "AGT", ["name"] = "Outcome", ["type"] = "single-select",
            ["config"] = new { options = new[] { new { id = "go", label = "Go" }, new { id = "stop", label = "Stop" } } },
        });
        Assert.NotEqual(true, field.IsError);
        var fieldId = field.StructuredContent!.Value.GetProperty("id").GetGuid();

        var renamed = await client.CallToolAsync("projects_update_field", new Dictionary<string, object?>
        {
            ["projectKey"] = "AGT", ["fieldId"] = fieldId, ["name"] = "Result",
        });
        Assert.Equal("Result", renamed.StructuredContent!.Value.GetProperty("name").GetString());
        Assert.Contains("stop", renamed.StructuredContent!.Value.GetProperty("config").GetRawText());

        var set = await client.CallToolAsync("projects_set_type_fields", new Dictionary<string, object?>
        {
            ["projectKey"] = "AGT", ["itemTypeId"] = taskType,
            ["fields"] = new[] { new { fieldId, isRequired = true, defaultValue = (string?)null } },
        });
        Assert.NotEqual(true, set.IsError);

        var item = await client.CallToolAsync("projects_create_item", new Dictionary<string, object?>
        {
            ["projectKey"] = "AGT", ["itemTypeId"] = taskType, ["title"] = "Try it",
            ["custom"] = new Dictionary<string, object?> { [fieldId.ToString()] = "stop" },
        });
        var missing = await client.CallToolAsync("projects_create_item", new Dictionary<string, object?>
        {
            ["projectKey"] = "AGT", ["itemTypeId"] = taskType, ["title"] = "No outcome",
        });

        Assert.NotEqual(true, item.IsError);
        Assert.Equal("stop", item.StructuredContent!.Value.GetProperty("custom").GetProperty(fieldId.ToString()).GetString());
        Assert.True(missing.IsError);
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
