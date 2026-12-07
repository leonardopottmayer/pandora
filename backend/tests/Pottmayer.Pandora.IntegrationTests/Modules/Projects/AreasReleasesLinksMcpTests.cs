using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>The Projects J5 tools (areas, releases, links, bulk edit) through the MCP server.</summary>
[Collection("Integration")]
public sealed class AreasReleasesLinksMcpTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string McpPath = "/api/mcp";

    private readonly HttpClient _user = factory.CreateClient();
    private readonly List<McpClient> _clients = [];

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, factory.ConnectionString, "j5-agent@example.com", "j5-agent");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
    }

    [Fact]
    public async Task Agents_organise_items_by_area_and_release_link_them_and_edit_them_in_bulk()
    {
        var client = await ConnectAsync(await CreateKeyAsync());
        await CallAsync(client, "projects_create_project", new() { ["key"] = "AGT", ["name"] = "Agent", ["template"] = "agile" });
        var project = await CallAsync(client, "projects_get_project", new() { ["key"] = "AGT" });
        var storyType = project.GetProperty("types").EnumerateArray().Single(t => t.GetProperty("name").GetString() == "User Story");
        var typeId = storyType.GetProperty("id").GetGuid();

        var backend = await CallAsync(client, "projects_create_area", new() { ["key"] = "AGT", ["name"] = "Backend" });
        var api = await CallAsync(client, "projects_create_area", new() { ["key"] = "AGT", ["name"] = "API", ["parentId"] = backend.GetProperty("id").GetGuid() });
        var apiId = api.GetProperty("id").GetGuid();
        var renamed = await CallAsync(client, "projects_update_area", new() { ["key"] = "AGT", ["areaId"] = apiId, ["name"] = "Api" });
        var moved = await CallAsync(client, "projects_move_area", new() { ["key"] = "AGT", ["areaId"] = apiId, ["position"] = 0 });
        var areas = await CallAsync(client, "projects_list_areas", new() { ["key"] = "AGT" });

        var release = await CallAsync(client, "projects_create_release", new() { ["key"] = "AGT", ["name"] = "1.0", ["targetDate"] = "2027-01-15" });
        var releaseId = release.GetProperty("id").GetGuid();
        var shipped = await CallAsync(client, "projects_update_release", new() { ["key"] = "AGT", ["releaseId"] = releaseId, ["state"] = "released" });
        var releases = await CallAsync(client, "projects_list_releases", new() { ["key"] = "AGT" });

        var first = await CallAsync(client, "projects_create_item", new()
        {
            ["projectKey"] = "AGT", ["itemTypeId"] = typeId, ["title"] = "First", ["areaId"] = apiId, ["releaseId"] = releaseId,
        });
        var second = await CallAsync(client, "projects_create_item", new() { ["projectKey"] = "AGT", ["itemTypeId"] = typeId, ["title"] = "Second" });
        var firstKey = first.GetProperty("key").GetString();
        var secondKey = second.GetProperty("key").GetString();
        var cleared = await CallAsync(client, "projects_update_item", new() { ["itemKey"] = firstKey, ["releaseId"] = "" });

        var added = await CallAsync(client, "projects_add_link", new() { ["itemKey"] = firstKey, ["kind"] = "blocks", ["targetKey"] = secondKey });
        var fromSecond = await CallAsync(client, "projects_list_links", new() { ["itemKey"] = secondKey });
        var removed = await CallAsync(client, "projects_remove_link", new() { ["itemKey"] = firstKey, ["kind"] = "blocks", ["targetKey"] = secondKey });

        var bulk = await CallAsync(client, "projects_bulk_edit", new()
        {
            ["projectKey"] = "AGT", ["itemKeys"] = new[] { firstKey, secondKey }, ["releaseId"] = releaseId, ["addTags"] = new[] { "agent" },
        });
        var secondAfter = await CallAsync(client, "projects_get_item", new() { ["itemKey"] = secondKey });

        var deletedArea = await CallAsync(client, "projects_delete_area", new() { ["key"] = "AGT", ["areaId"] = apiId });
        var deletedRelease = await CallAsync(client, "projects_delete_release", new() { ["key"] = "AGT", ["releaseId"] = releaseId });
        var firstAfter = await CallAsync(client, "projects_get_item", new() { ["itemKey"] = firstKey });

        Assert.Equal("Backend › Api", renamed.GetProperty("path").GetString());
        Assert.Equal("Api", moved[0].GetProperty("name").GetString());
        Assert.Equal(2, areas.GetArrayLength());
        Assert.Equal("released", shipped.GetProperty("state").GetString());
        Assert.Equal("2027-01-15", shipped.GetProperty("targetDate").GetString());
        Assert.Equal(1, releases.GetArrayLength());
        Assert.Equal(apiId, first.GetProperty("areaId").GetGuid());
        Assert.Equal(JsonValueKind.Null, cleared.GetProperty("releaseId").ValueKind);
        Assert.Equal(apiId, cleared.GetProperty("areaId").GetGuid());
        Assert.Equal("blocks", added[0].GetProperty("label").GetString());
        Assert.Equal("blocked by", fromSecond[0].GetProperty("label").GetString());
        Assert.True(removed.GetBoolean());
        Assert.Equal(2, bulk.GetProperty("updated").GetInt32());
        Assert.Equal(releaseId, secondAfter.GetProperty("releaseId").GetGuid());
        Assert.Equal(["agent"], secondAfter.GetProperty("tags").EnumerateArray().Select(t => t.GetString()));
        Assert.True(deletedArea.GetBoolean());
        Assert.True(deletedRelease.GetBoolean());
        Assert.Equal(JsonValueKind.Null, firstAfter.GetProperty("areaId").ValueKind);
        Assert.Equal(JsonValueKind.Null, firstAfter.GetProperty("releaseId").ValueKind);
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
