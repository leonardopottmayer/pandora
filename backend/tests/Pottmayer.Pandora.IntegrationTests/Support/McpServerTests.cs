using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Npgsql;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Support;

/// <summary>The MCP server (docs/architecture/en/mcp-server.md), through the SDK's own client.</summary>
[Collection("Integration")]
public sealed class McpServerTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string McpPath = "/api/mcp";
    private const string Initialize = """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"tests","version":"1"}}}""";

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
    public async Task Only_an_api_key_reaches_the_endpoint()
    {
        // No key, and a browser session: both refused.
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().SendAsync(InitializeRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _user.SendAsync(InitializeRequest())).StatusCode);

        var key = factory.CreateClient();
        key.DefaultRequestHeaders.Add("X-Api-Key", await CreateKeyAsync("full"));
        Assert.Equal(HttpStatusCode.OK, (await key.SendAsync(InitializeRequest())).StatusCode);
    }

    [Fact]
    public async Task A_listed_key_sees_only_its_tools_and_cannot_call_the_others()
    {
        var client = await ConnectAsync(await CreateKeyAsync("listed", ["goals.goals.read"]));

        var tools = await client.ListToolsAsync();

        // The guide needs no permission: every key can read how the tools work.
        Assert.Equal(["goals_get_today", "goals_list_goals", "goals_list_sources", "pandora_guide"], tools.Select(t => t.Name).Order());
        var refused = await Assert.ThrowsAsync<McpProtocolException>(() => client.CallToolAsync(
            "goals_create_goal", new Dictionary<string, object?> { ["name"] = "Read" }).AsTask());
        Assert.Contains("Unknown tool: 'goals_create_goal'", refused.Message);
    }

    [Fact]
    public async Task A_tool_call_creates_data_and_answers_with_it()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));

        var created = await client.CallToolAsync("goals_create_goal", new Dictionary<string, object?>
        {
            ["name"] = "Read", ["kind"] = "quantity", ["shape"] = "recurring", ["rule"] = "at-least",
            ["period"] = "day", ["target"] = 10, ["unit"] = "pages",
        });

        Assert.NotEqual(true, created.IsError);
        var goal = created.StructuredContent!.Value;
        Assert.Equal("Read", goal.GetProperty("name").GetString());

        var listed = await client.CallToolAsync("goals_list_goals");
        var goals = listed.StructuredContent!.Value;
        Assert.Equal(goal.GetProperty("id").GetString(), Assert.Single(goals.EnumerateArray()).GetProperty("id").GetString());
    }

    [Fact]
    public async Task A_failed_use_case_comes_back_as_a_tool_error_with_its_code()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));

        var result = await client.CallToolAsync("goals_add_entry", new Dictionary<string, object?>
        {
            ["goalId"] = Guid.NewGuid(), ["occurredOn"] = "2026-12-06",
        });

        Assert.True(result.IsError);
        Assert.Contains("Goals.NotFound", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    [Fact]
    public async Task Agenda_tools_take_kebab_case_values_and_refuse_unknown_ones()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));

        var list = await client.CallToolAsync("agenda_create_task_list", new Dictionary<string, object?> { ["name"] = "MCP" });
        var listId = list.StructuredContent!.Value.GetProperty("id").GetGuid();
        await client.CallToolAsync("agenda_create_task", new Dictionary<string, object?>
        {
            ["listId"] = listId, ["title"] = "Via agent", ["priority"] = "high",
        });

        var todo = await client.CallToolAsync("agenda_list_tasks", new Dictionary<string, object?>
        {
            ["listId"] = listId, ["status"] = "todo",
        });
        var inProgress = await client.CallToolAsync("agenda_list_tasks", new Dictionary<string, object?>
        {
            ["listId"] = listId, ["status"] = "in-progress",
        });
        var unknown = await client.CallToolAsync("agenda_list_tasks", new Dictionary<string, object?> { ["status"] = "later" });
        var badScope = await client.CallToolAsync("agenda_delete_event", new Dictionary<string, object?>
        {
            ["id"] = Guid.NewGuid(), ["scope"] = "some",
        });

        Assert.Contains("Via agent", todo.StructuredContent!.Value.GetRawText());
        Assert.Equal(0, inProgress.StructuredContent!.Value.GetArrayLength());
        Assert.True(unknown.IsError);
        Assert.True(badScope.IsError);
    }

    [Fact]
    public async Task Structured_content_keeps_null_fields_the_output_schema_requires()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        await client.CallToolAsync("agenda_create_task_list", new Dictionary<string, object?> { ["name"] = "Nulls" });

        var lists = await client.CallToolAsync("agenda_list_task_lists");

        // Claude Code validates results against the output schema, which lists archivedAt as required.
        var list = lists.StructuredContent!.Value.EnumerateArray().First();
        Assert.Equal(JsonValueKind.Null, list.GetProperty("archivedAt").ValueKind);
    }

    [Fact]
    public async Task Finances_tools_record_an_expense_and_list_it()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));

        var account = await client.CallToolAsync("finances_create_account", new Dictionary<string, object?>
        {
            ["name"] = "Wallet", ["type"] = "cash", ["currency"] = "BRL",
        });
        var accountId = account.StructuredContent!.Value.GetProperty("id").GetGuid();
        var expense = await client.CallToolAsync("finances_create_transaction", new Dictionary<string, object?>
        {
            ["kind"] = "expense", ["amount"] = 12.5m, ["occurredOn"] = "2026-12-06", ["description"] = "Coffee",
            ["accountId"] = accountId,
        });
        var listed = await client.CallToolAsync("finances_list_transactions", new Dictionary<string, object?>
        {
            ["accountId"] = accountId,
        });

        Assert.NotEqual(true, expense.IsError);
        Assert.Contains("Coffee", Assert.Single(listed.StructuredContent!.Value.EnumerateArray()).GetRawText());
    }

    [Fact]
    public async Task Notes_tools_write_text_and_a_title_edit_keeps_the_blocks()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));

        var created = await client.CallToolAsync("notes_create_page", new Dictionary<string, object?>
        {
            ["title"] = "Trip", ["text"] = "# Plan\n- book the flight",
        });
        var pageId = created.StructuredContent!.Value.GetProperty("id").GetGuid();
        await client.CallToolAsync("notes_append_to_page", new Dictionary<string, object?>
        {
            ["id"] = pageId, ["text"] = "- pack",
        });
        var renamed = await client.CallToolAsync("notes_update_page", new Dictionary<string, object?>
        {
            ["id"] = pageId, ["title"] = "Trip to Lisbon",
        });

        var page = renamed.StructuredContent!.Value;
        Assert.Equal("Trip to Lisbon", page.GetProperty("title").GetString());
        var blocks = page.GetProperty("content").GetProperty("blocks").GetRawText();
        Assert.Contains("book the flight", blocks);
        Assert.Contains("pack", blocks);
    }

    [Fact]
    public async Task Projects_tools_create_a_tree_and_comment_in_text()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));

        await client.CallToolAsync("projects_create_project", new Dictionary<string, object?>
        {
            ["key"] = "AGT", ["name"] = "Agent", ["template"] = "basic",
        });
        var project = await client.CallToolAsync("projects_get_project", new Dictionary<string, object?> { ["key"] = "AGT" });
        var types = project.StructuredContent!.Value.GetProperty("types").EnumerateArray().ToList();
        Guid TypeId(string name) => types.Single(t => t.GetProperty("name").GetString() == name).GetProperty("id").GetGuid();

        await client.CallToolAsync("projects_create_item", new Dictionary<string, object?>
        {
            ["projectKey"] = "AGT", ["itemTypeId"] = TypeId("Epic"), ["title"] = "Launch",
        });
        var issue = await client.CallToolAsync("projects_create_item", new Dictionary<string, object?>
        {
            ["projectKey"] = "AGT", ["itemTypeId"] = TypeId("Issue"), ["title"] = "Landing page", ["parentKey"] = "AGT-1",
            ["description"] = "# Scope\n- hero",
        });
        var comment = await client.CallToolAsync("projects_add_comment", new Dictionary<string, object?>
        {
            ["itemKey"] = "AGT-2", ["text"] = "Looks good",
        });

        Assert.NotEqual(true, issue.IsError);
        var item = issue.StructuredContent!.Value;
        Assert.Equal("AGT-1", item.GetProperty("parentKey").GetString());
        Assert.Equal("# Scope\n- hero", item.GetProperty("descriptionText").GetString());
        Assert.Equal("Looks good", comment.StructuredContent!.Value.GetProperty("bodyText").GetString());
    }

    [Fact]
    public async Task An_agent_uploads_an_image_with_its_key_and_puts_it_on_a_board()
    {
        var key = await CreateKeyAsync("full");
        var client = await ConnectAsync(key);
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "Pictures" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();

        // As curl -F file=@... does, over REST with the same key.
        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Api-Key", key);
        using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgba32>(1600, 800);
        using var bytes = new MemoryStream();
        SixLabors.ImageSharp.ImageExtensions.SaveAsPng(image, bytes);
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes.ToArray());
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "diagram.png");
        var upload = await http.PostAsync("/api/v1/whiteboards/images", form);
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var imageId = (await upload.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("id").GetString();

        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "image", image = imageId, x = 0, y = 0 },
                new { type = "pen", x = 0, y = 500, w = 100, h = 50, points = new[] { 0, 0, 0.5, 1, 1, 0 }, stroke = "red" },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var read = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId });
        var items = read.StructuredContent!.Value.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal("diagram.png", items[0].GetProperty("name").GetString());
        Assert.Equal((800d, 400d), (items[0].GetProperty("w").GetDouble(), items[0].GetProperty("h").GetDouble()));
        Assert.Equal(3, items[1].GetProperty("pointCount").GetInt32());
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync($"/api/v1/whiteboards/images/{imageId}/preview")).StatusCode);
    }

    [Fact]
    public async Task An_agent_adds_text_and_a_locked_shape_and_sets_the_board()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "W1" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "text", x = 0, y = 0, text = "Title", font = "serif", valign = "top" },
                new { type = "shape", shape = "basic.star", x = 300, y = 0, locked = true, fillOpacity = 0.5 },
                new { type = "sticky", x = 600, y = 0, text = "Fits" },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var settings = await client.CallToolAsync("whiteboards_update_board_settings", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["background"] = "gray", ["view"] = new { x = 0, y = 0, w = 900, h = 300 },
        });
        Assert.NotEqual(true, settings.IsError);

        var read = (await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId })).StructuredContent!.Value;
        var items = read.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(("text", "serif"), (items[0].GetProperty("type").GetString(), items[0].GetProperty("style").GetProperty("font").GetString()));
        Assert.True(items[1].GetProperty("locked").GetBoolean());
        Assert.Equal(0.5, items[1].GetProperty("style").GetProperty("fillOpacity").GetDouble());
        Assert.Equal("auto", items[2].GetProperty("style").GetProperty("fontSize").GetString());
        Assert.Equal("gray", read.GetProperty("board").GetProperty("background").GetString());
        Assert.Equal(900, read.GetProperty("board").GetProperty("view").GetProperty("w").GetDouble());

        var cleared = await client.CallToolAsync("whiteboards_update_board_settings",
            new Dictionary<string, object?> { ["boardId"] = boardId, ["clearView"] = true });
        Assert.NotEqual(true, cleared.IsError);
        var bad = await client.CallToolAsync("whiteboards_update_board_settings",
            new Dictionary<string, object?> { ["boardId"] = boardId, ["background"] = "nope" });
        Assert.True(bad.IsError);
    }

    [Fact]
    public async Task An_agent_bends_a_connector_and_turns_line_jumps_on()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "W2" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "sticky", key = "a", x = 0, y = 0 },
                new { type = "sticky", key = "b", x = 600, y = 0 },
                new { type = "connector", from = new { item = "a" }, to = new { item = "b" }, waypoints = new[] { 400, 300 } },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var connectorId = added.StructuredContent!.Value.GetProperty("ids")[2].GetString();
        var jumps = await client.CallToolAsync("whiteboards_update_board_settings",
            new Dictionary<string, object?> { ["boardId"] = boardId, ["lineJumps"] = true });
        Assert.NotEqual(true, jumps.IsError);

        var read = (await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId })).StructuredContent!.Value;
        var connector = read.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("type").GetString() == "connector");
        Assert.Equal([400d, 300d], connector.GetProperty("waypoints").EnumerateArray().Select(p => p.GetDouble()));
        Assert.True(read.GetProperty("board").GetProperty("lineJumps").GetBoolean());

        var cleared = await client.CallToolAsync("whiteboards_update_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["changes"] = new object[] { new { id = connectorId, waypoints = Array.Empty<double>() } },
        });
        Assert.NotEqual(true, cleared.IsError);
        read = (await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId })).StructuredContent!.Value;
        connector = read.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("type").GetString() == "connector");
        Assert.False(connector.TryGetProperty("waypoints", out var left) && left.ValueKind != System.Text.Json.JsonValueKind.Null);
    }

    [Fact]
    public async Task An_agent_builds_a_mind_map_in_one_call_and_reshapes_it()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "W3" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "shape", shape = "mindmap.root", key = "root", x = 0, y = 0, text = "Trip" },
                new { type = "shape", key = "go", treeParent = "root", text = "Go" },
                new { type = "shape", key = "stay", treeParent = "root", text = "Stay" },
                new { type = "shape", treeParent = "go", text = "Train" },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var ids = added.StructuredContent!.Value.GetProperty("ids").EnumerateArray().Select(i => i.GetString()!).ToList();

        async Task<Dictionary<string, System.Text.Json.JsonElement>> ReadAsync() =>
            (await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId }))
                .StructuredContent!.Value.GetProperty("items").EnumerateArray().ToDictionary(i => i.GetProperty("id").GetString()!);
        var items = await ReadAsync();
        Assert.Equal("right", items[ids[0]].GetProperty("treeLayout").GetString());
        Assert.Equal(ids[0], items[ids[1]].GetProperty("treeParent").GetString());
        Assert.Equal("mindmap.subtopic", items[ids[3]].GetProperty("shape").GetString());
        Assert.Equal(280, items[ids[1]].GetProperty("x").GetDouble());
        Assert.True(items[ids[1]].GetProperty("y").GetDouble() < items[ids[2]].GetProperty("y").GetDouble());

        // "Stay" moves under "Go"; the root collapses.
        var moved = await client.CallToolAsync("whiteboards_update_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["changes"] = new object[] { new { id = ids[2], treeParent = ids[1] } },
        });
        Assert.NotEqual(true, moved.IsError);
        items = await ReadAsync();
        Assert.Equal(ids[1], items[ids[2]].GetProperty("treeParent").GetString());
        Assert.Equal(items[ids[3]].GetProperty("x").GetDouble(), items[ids[2]].GetProperty("x").GetDouble());
        var collapsed = await client.CallToolAsync("whiteboards_update_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["changes"] = new object[] { new { id = ids[0], collapsed = true } },
        });
        Assert.NotEqual(true, collapsed.IsError);
        items = await ReadAsync();
        Assert.True(items[ids[0]].GetProperty("collapsed").GetBoolean());
    }

    [Fact]
    public async Task An_agent_adds_an_icon_and_a_logo_and_an_unknown_name_gets_a_hint()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "W4" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "icon", icon = "lucide:server", key = "api", x = 0, y = 0, text = "API" },
                new { type = "icon", icon = "simple:postgresql", key = "db", x = 200, y = 0, w = 96, text = "Orders" },
                new { type = "connector", from = new { item = "api" }, to = new { item = "db" } },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var ids = added.StructuredContent!.Value.GetProperty("ids").EnumerateArray().Select(i => i.GetString()!).ToList();

        var items = (await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId }))
            .StructuredContent!.Value.GetProperty("items").EnumerateArray().ToDictionary(i => i.GetProperty("id").GetString()!);
        Assert.Equal("lucide:server", items[ids[0]].GetProperty("icon").GetString());
        Assert.Equal("API", items[ids[0]].GetProperty("plainText").GetString());
        Assert.Equal("#4169E1", items[ids[1]].GetProperty("fill").GetString());
        Assert.Equal(96, items[ids[1]].GetProperty("h").GetDouble());

        var wrong = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["items"] = new object[] { new { type = "icon", icon = "simple:postgres", x = 0, y = 0 } },
        });
        Assert.True(wrong.IsError);
        Assert.Contains("simple:postgresql", Assert.IsType<TextContentBlock>(Assert.Single(wrong.Content)).Text);
    }

    [Fact]
    public async Task An_agent_sets_layers_and_links_items()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "W5" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var layers = await client.CallToolAsync("whiteboards_update_board_settings", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["layers"] = new object[] { new { id = "base" }, new { id = "notes", name = "Notes", hidden = true } },
        });
        Assert.NotEqual(true, layers.IsError);
        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "shape", key = "a", x = 0, y = 0, text = "Overview", link = "item:b" },
                new { type = "sticky", key = "b", x = 400, y = 0, layer = "notes", link = "https://example.com" },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var ids = added.StructuredContent!.Value.GetProperty("ids").EnumerateArray().Select(i => i.GetString()!).ToList();

        var read = (await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId })).StructuredContent!.Value;
        var items = read.GetProperty("items").EnumerateArray().ToDictionary(i => i.GetProperty("id").GetString()!);
        Assert.Equal($"item:{ids[1]}", items[ids[0]].GetProperty("link").GetString());
        Assert.Equal("notes", items[ids[1]].GetProperty("layer").GetString());
        Assert.True(read.GetProperty("board").GetProperty("layers")[1].GetProperty("hidden").GetBoolean());

        var wrong = await client.CallToolAsync("whiteboards_update_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["changes"] = new object[] { new { id = ids[0], layer = "nope" } },
        });
        Assert.True(wrong.IsError);
    }

    [Fact]
    public async Task An_agent_adds_a_code_block_a_grid_and_a_flip_card_and_reads_them_back()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "W6" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "code", x = 0, y = 0, code = "SELECT 1;\nSELECT 2;", language = "sql", lineNumbers = true },
                new { type = "grid", x = 600, y = 0, title = "Plan", cells = new object[] { new object[] { "Step", "Owner" }, new object[] { "Build", new { text = "Ana", fill = "green" } } } },
                new { type = "card", x = 0, y = 400, text = "Question", back = "Answer" },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var ids = added.StructuredContent!.Value.GetProperty("ids").EnumerateArray().Select(i => i.GetString()!).ToList();

        var turned = await client.CallToolAsync("whiteboards_update_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["changes"] = new object[] { new { id = ids[2], flipped = true } },
        });
        Assert.NotEqual(true, turned.IsError);

        var read = (await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId })).StructuredContent!.Value;
        var items = read.GetProperty("items").EnumerateArray().ToDictionary(i => i.GetProperty("id").GetString()!);
        Assert.Equal("sql", items[ids[0]].GetProperty("language").GetString());
        Assert.Equal("SELECT 1;\nSELECT 2;", items[ids[0]].GetProperty("code").GetString());
        Assert.Equal("Plan\nStep | Owner\nBuild | Ana", items[ids[1]].GetProperty("plainText").GetString());
        Assert.Equal("green", items[ids[1]].GetProperty("cells")[1][1].GetProperty("fill").GetString());
        Assert.True(items[ids[2]].GetProperty("flipped").GetBoolean());
        Assert.Equal("Question\nback: Answer", items[ids[2]].GetProperty("plainText").GetString());

        var wrong = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["items"] = new object[] { new { type = "code", x = 0, y = 0, language = "cobol" } },
        });
        Assert.True(wrong.IsError);
    }

    [Fact]
    public async Task An_agent_starts_a_board_from_a_template_and_sees_its_picture()
    {
        var key = await CreateKeyAsync("full");
        var client = await ConnectAsync(key);
        var templates = await client.CallToolAsync("whiteboards_list_templates");
        Assert.Contains(templates.StructuredContent!.Value.EnumerateArray(), t => t.GetProperty("id").GetString() == "retrospective");
        var board = await client.CallToolAsync("whiteboards_create_board",
            new Dictionary<string, object?> { ["name"] = "Retro", ["templateId"] = "retrospective" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var read = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId });
        var frame = read.StructuredContent!.Value.GetProperty("items").EnumerateArray().First(i => i.GetProperty("type").GetString() == "frame");

        var none = await client.CallToolAsync("whiteboards_get_board_picture", new Dictionary<string, object?> { ["id"] = boardId });
        Assert.True(none.IsError);

        // The web takes the picture: 1 px a board unit, the area starting at (-40, -40).
        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Api-Key", key);
        using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgba32>(2000, 900);
        using var bytes = new MemoryStream();
        SixLabors.ImageSharp.ImageExtensions.SaveAsPng(image, bytes);
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes.ToArray());
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "picture.png");
        foreach (var (k, v) in new[] { ("version", "1"), ("x", "-40"), ("y", "-40"), ("w", "2000"), ("h", "900") })
            form.Add(new StringContent(v), k);
        Assert.Equal(HttpStatusCode.OK, (await http.PutAsync($"/api/v1/whiteboards/boards/{boardId}/picture", form)).StatusCode);

        var whole = await client.CallToolAsync("whiteboards_get_board_picture", new Dictionary<string, object?> { ["id"] = boardId });
        Assert.NotEqual(true, whole.IsError);
        Assert.Equal("image/png", Assert.IsType<ImageContentBlock>(whole.Content[0]).MimeType);
        var part = await client.CallToolAsync("whiteboards_get_board_picture",
            new Dictionary<string, object?> { ["id"] = boardId, ["frameId"] = frame.GetProperty("id").GetString() });
        var cut = SixLabors.ImageSharp.Image.Identify(Assert.IsType<ImageContentBlock>(part.Content[0]).DecodedData.ToArray());
        Assert.Equal((600, 800), (cut.Width, cut.Height));
    }

    [Fact]
    public async Task Whiteboards_tools_draw_change_and_read_items_as_text()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));

        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "Ideas" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "sticky", x = 0, y = 0, text = "First\nidea" },
                new { type = "shape", shape = "basic.diamond", x = 240, y = 0, fill = "blue" },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var ids = added.StructuredContent!.Value.GetProperty("ids").EnumerateArray().Select(i => i.GetString()).ToList();

        await client.CallToolAsync("whiteboards_update_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["changes"] = new object[] { new { id = ids[1], x = 300, text = "Decide" } },
        });
        await client.CallToolAsync("whiteboards_delete_items", new Dictionary<string, object?> { ["boardId"] = boardId, ["ids"] = new[] { ids[0] } });
        var bad = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["items"] = new object[] { new { type = "circle", x = 0, y = 0 } },
        });
        var read = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId });

        Assert.True(bad.IsError);
        Assert.Contains("Whiteboards.InvalidItem", Assert.IsType<TextContentBlock>(Assert.Single(bad.Content)).Text);
        var content = read.StructuredContent!.Value;
        Assert.Equal(4, content.GetProperty("version").GetInt32());
        var item = Assert.Single(content.GetProperty("items").EnumerateArray());
        Assert.Equal("basic.diamond", item.GetProperty("shape").GetString());
        Assert.Equal(300, item.GetProperty("x").GetDouble());
        Assert.Equal("Decide", item.GetProperty("plainText").GetString());
        Assert.Equal("blue", item.GetProperty("fill").GetString());
    }

    [Fact]
    public async Task Whiteboards_tools_write_and_read_rich_text_in_notes_format()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "Plan" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var text = JsonNode.Parse("""
            [{"type":"paragraph","content":[{"text":"Due ","marks":[{"type":"bold"}]},{"text":"Friday"}]},
             {"type":"bulleted","content":[{"text":"docs"}],"children":[{"type":"numbered","content":[{"text":"api"}]}]}]
            """);

        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["items"] = new object[] { new { type = "sticky", x = 0, y = 0, text, align = "left" } },
        });
        var bad = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[] { new { type = "sticky", x = 0, y = 0, text = JsonNode.Parse("""
                [{"type":"paragraph","content":[{"text":"x","marks":[{"type":"link","attrs":{"href":"javascript:alert(1)"}}]}]}]
                """) } },
        });
        var read = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId });

        Assert.NotEqual(true, added.IsError);
        Assert.True(bad.IsError);
        var item = Assert.Single(read.StructuredContent!.Value.GetProperty("items").EnumerateArray());
        Assert.Equal(text!.ToJsonString(), JsonNode.Parse(item.GetProperty("text").GetRawText())!.ToJsonString());
        Assert.Equal("Due Friday\n- docs\n  1. api", item.GetProperty("plainText").GetString());
        Assert.Equal("left", item.GetProperty("align").GetString());
    }

    [Fact]
    public async Task An_agent_takes_its_own_change_back_from_the_board_history()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "Undo" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var sticky = new object[] { new { type = "sticky", x = 0, y = 0, text = "Mess" } };

        // The first change keeps the empty board; a second one within the minute keeps nothing.
        await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?> { ["boardId"] = boardId, ["items"] = sticky });
        await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?> { ["boardId"] = boardId, ["items"] = sticky });
        static List<JsonElement> Entries(CallToolResult r) =>
            [.. (r.StructuredContent!.Value.ValueKind == JsonValueKind.Array ? r.StructuredContent!.Value : r.StructuredContent!.Value.GetProperty("result")).EnumerateArray()];
        var versions = Entries(await client.CallToolAsync("whiteboards_list_versions", new Dictionary<string, object?> { ["boardId"] = boardId }));
        var before = Assert.Single(versions);
        Assert.Equal("agent", before.GetProperty("source").GetString());

        var old = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId, ["historyVersion"] = 1 });
        Assert.Equal(0, old.StructuredContent!.Value.GetProperty("items").GetArrayLength());

        var restored = await client.CallToolAsync("whiteboards_restore_version", new Dictionary<string, object?> { ["boardId"] = boardId, ["number"] = 1 });
        Assert.NotEqual(true, restored.IsError);
        var now = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId });
        Assert.Equal(0, now.StructuredContent!.Value.GetProperty("items").GetArrayLength());
        var kept = Entries(await client.CallToolAsync("whiteboards_list_versions", new Dictionary<string, object?> { ["boardId"] = boardId }))[0];
        Assert.Equal(("restore", 1L, 2), (kept.GetProperty("source").GetString(), kept.GetProperty("restoredFrom").GetInt64(), kept.GetProperty("itemCount").GetInt32()));
        Assert.True((await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId, ["historyVersion"] = 9 })).IsError);
    }

    [Fact]
    public async Task Whiteboards_tools_connect_two_shapes_in_one_call_and_delete_the_connector_with_a_shape()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "Flow" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();

        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "shape", x = 0, y = 0, text = "Start", key = "start" },
                new { type = "shape", shape = "basic.diamond", x = 300, y = 0, text = "Ok?", key = "check" },
                new { type = "connector", from = new { item = "start", anchor = "right" }, to = new { item = "check" }, routing = "elbow", label = "go" },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var ids = added.StructuredContent!.Value.GetProperty("ids").EnumerateArray().Select(i => i.GetString()).ToList();

        var read = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId });
        var connector = read.StructuredContent!.Value.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("type").GetString() == "connector");
        Assert.Equal(ids[0], connector.GetProperty("from").GetProperty("item").GetString());
        Assert.Equal(ids[1], connector.GetProperty("to").GetProperty("item").GetString());
        Assert.Equal("elbow", connector.GetProperty("routing").GetString());
        Assert.Equal("go", connector.GetProperty("plainLabel").GetString());
        Assert.Equal("triangle", connector.GetProperty("style").GetProperty("endArrow").GetString());

        var deleted = await client.CallToolAsync("whiteboards_delete_items", new Dictionary<string, object?> { ["boardId"] = boardId, ["ids"] = new[] { ids[0] } });
        var removed = deleted.StructuredContent!.Value.GetProperty("ids").EnumerateArray().Select(i => i.GetString()).ToList();
        Assert.Equal([ids[0], ids[2]], removed);
        var after = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId });
        Assert.Equal(ids[1], Assert.Single(after.StructuredContent!.Value.GetProperty("items").EnumerateArray()).GetProperty("id").GetString());
    }

    [Fact]
    public async Task Whiteboards_tools_add_a_frame_with_stickies_align_them_and_delete_the_frame_with_them()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "Plan" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();

        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "frame", x = 0, y = 0, title = "Week", key = "week" },
                new { type = "sticky", x = 20, y = 20, text = "Mon", parent = "week" },
                new { type = "sticky", x = 250, y = 90, text = "Tue", parent = "week" },
                new { type = "sticky", x = 500, y = 40, text = "Wed", parent = "week" },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var ids = added.StructuredContent!.Value.GetProperty("ids").EnumerateArray().Select(i => i.GetString()!).ToList();

        var aligned = await client.CallToolAsync("whiteboards_align_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId, ["ids"] = ids.Skip(1).ToArray(), ["how"] = "top",
        });
        Assert.NotEqual(true, aligned.IsError);

        var read = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId });
        var items = read.StructuredContent!.Value.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal("Week", items.Single(i => i.GetProperty("id").GetString() == ids[0]).GetProperty("title").GetString());
        var stickies = items.Where(i => i.GetProperty("type").GetString() == "sticky").ToList();
        Assert.All(stickies, s => Assert.Equal(ids[0], s.GetProperty("parent").GetString()));
        Assert.All(stickies, s => Assert.Equal(20, s.GetProperty("y").GetDouble()));

        var deleted = await client.CallToolAsync("whiteboards_delete_items", new Dictionary<string, object?> { ["boardId"] = boardId, ["ids"] = new[] { ids[0] } });
        Assert.Equal(4, deleted.StructuredContent!.Value.GetProperty("ids").GetArrayLength());
        var after = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId });
        Assert.Equal(0, after.StructuredContent!.Value.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Whiteboards_tools_list_the_shape_libraries_and_draw_an_er_and_a_uml_diagram()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        var libraries = await client.CallToolAsync("whiteboards_list_shape_libraries");
        Assert.NotEqual(true, libraries.IsError);
        var byName = libraries.StructuredContent!.Value.GetProperty("libraries").EnumerateArray()
            .ToDictionary(l => l.GetProperty("name").GetString()!, l => l.GetProperty("shapes"));
        Assert.Equal(["basic", "flowchart", "org", "mindmap", "bpmn", "uml", "er", "dfd", "vsm", "ai"], byName.Keys);
        var entity = byName["er"].EnumerateArray().Single(s => s.GetProperty("name").GetString() == "er.entity");
        Assert.Equal("attributes", Assert.Single(entity.GetProperty("sections").EnumerateArray()).GetString());
        Assert.Contains("er-zero-many", libraries.StructuredContent!.Value.GetProperty("connectorEnds").EnumerateArray().Select(e => e.GetString()));

        var board = await client.CallToolAsync("whiteboards_create_board", new Dictionary<string, object?> { ["name"] = "Model" });
        var boardId = board.StructuredContent!.Value.GetProperty("id").GetGuid();
        var added = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[]
            {
                new { type = "shape", shape = "er.entity", x = 0, y = 0, text = "Customer", key = "c", sections = new { attributes = "PK id\nname" } },
                new { type = "shape", shape = "er.entity", x = 400, y = 0, text = "Order", key = "o", sections = new { attributes = "PK id" } },
                new { type = "connector", from = new { item = "c" }, to = new { item = "o" }, startArrow = "er-one", endArrow = "er-zero-many" },
                new { type = "shape", shape = "uml.class", x = 0, y = 300, text = "Animal", key = "a", sections = new { methods = "+ speak()" } },
                new { type = "shape", shape = "uml.class", x = 0, y = 600, text = "Dog", key = "d" },
                new { type = "connector", from = new { item = "d" }, to = new { item = "a" }, endArrow = "triangle-open" },
                new { type = "swimlane", x = 800, y = 0, title = "Flow", lanes = new[] { new { title = "A" }, new { title = "B" } }, key = "pool" },
                new { type = "shape", shape = "bpmn.task", x = 900, y = 50, text = "Do", parent = "pool" },
            },
        });
        Assert.NotEqual(true, added.IsError);
        var bad = await client.CallToolAsync("whiteboards_add_items", new Dictionary<string, object?>
        {
            ["boardId"] = boardId,
            ["items"] = new object[] { new { type = "shape", shape = "uml.class", x = 0, y = 0, sections = new { role = "x" } } },
        });
        Assert.True(bad.IsError);

        var read = await client.CallToolAsync("whiteboards_get_board", new Dictionary<string, object?> { ["id"] = boardId });
        var items = read.StructuredContent!.Value.GetProperty("items").EnumerateArray().ToList();
        var customer = items.Single(i => i.GetProperty("plainText").GetString()!.StartsWith("Customer", StringComparison.Ordinal));
        Assert.Equal("Customer\nattributes: PK id; name", customer.GetProperty("plainText").GetString());
        Assert.Equal(200, customer.GetProperty("w").GetDouble());
        Assert.Equal(2, customer.GetProperty("sections").GetProperty("attributes").GetArrayLength());
        var ends = items.Where(i => i.GetProperty("type").GetString() == "connector")
            .Select(i => i.GetProperty("style").GetProperty("endArrow").GetString());
        Assert.Equal(["er-zero-many", "triangle-open"], ends);
        var pool = items.Single(i => i.GetProperty("type").GetString() == "swimlane");
        Assert.Equal(["A", "B"], pool.GetProperty("lanes").EnumerateArray().Select(l => l.GetProperty("title").GetString()));
        Assert.Equal(pool.GetProperty("id").GetString(),
            items.Single(i => i.GetProperty("shape").ValueKind == JsonValueKind.String && i.GetProperty("shape").GetString() == "bpmn.task").GetProperty("parent").GetString());
    }

    [Fact]
    public async Task The_usage_log_names_the_tool_called()
    {
        var client = await ConnectAsync(await CreateKeyAsync("full"));
        await client.CallToolAsync("goals_list_goals");

        var operations = await WaitForOperationsAsync("mcp goals_list_goals");

        // Never POST /api/mcp: the tool called, or the protocol method (server/discover, tools/list) for the rest.
        Assert.Contains("mcp goals_list_goals", operations);
        Assert.All(operations, operation => Assert.StartsWith("mcp ", operation));
    }

    private static HttpRequestMessage InitializeRequest() => new(HttpMethod.Post, McpPath)
    {
        Content = new StringContent(Initialize, Encoding.UTF8, "application/json"),
        Headers = { { "Accept", "application/json, text/event-stream" } },
    };

    [Fact]
    public async Task The_server_points_to_the_guide_and_the_guide_serves_its_topics()
    {
        var client = await ConnectAsync(await CreateKeyAsync("listed", ["goals.goals.read"]));

        Assert.Contains("pandora_guide", client.ServerInstructions);
        var index = await client.CallToolAsync("pandora_guide");
        var topic = await client.CallToolAsync("pandora_guide", new Dictionary<string, object?> { ["topic"] = "notes-blocks" });
        var unknown = await client.CallToolAsync("pandora_guide", new Dictionary<string, object?> { ["topic"] = "nope" });

        var indexText = Assert.IsType<TextContentBlock>(Assert.Single(index.Content)).Text;
        foreach (var name in new[] { "overview", "notes-blocks", "finances-investments", "whiteboards" })
            Assert.Contains($"- {name}:", indexText);
        Assert.StartsWith("# Notes: page content", Assert.IsType<TextContentBlock>(Assert.Single(topic.Content)).Text);
        Assert.True(unknown.IsError);
        Assert.Contains("Unknown topic 'nope'", Assert.IsType<TextContentBlock>(Assert.Single(unknown.Content)).Text);
    }

    private async Task<string> CreateKeyAsync(string access, string[]? permissions = null)
    {
        var response = await _user.PostAsJsonAsync("/api/v1/identity/api-keys",
            new { name = "Agent", kind = "agent", access, permissions = permissions ?? [] });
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

    // Rows are written after the response is sent, so they may land a moment later.
    private async Task<List<string>> WaitForOperationsAsync(string last)
    {
        for (var attempt = 0; ; attempt++)
        {
            var operations = new List<string>();
            await using (var conn = new NpgsqlConnection(factory.ConnectionString))
            {
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand("SELECT operation FROM identity.idt011_api_key_request", conn);
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    operations.Add(reader.GetString(0));
            }
            if (operations.Contains(last) || attempt == 50) return operations;
            await Task.Delay(100);
        }
    }
}
