using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>
/// Covers the Projects J5 queries end to end: tree and text give the same rows, the goal query saved and run, group by,
/// tree mode, was-ever from the history, saved query permissions, and the board filter and style rules.
/// </summary>
[Collection("Integration")]
public sealed class QueriesTests : IAsyncLifetime
{
    private const string Url = "/api/v1/projects";
    private const string Goal = "type = Bug and state in category (proposed, in-progress) and assignee = @me and iteration = @current-sprint";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public QueriesTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>A Feature with two bugs in the active sprint (one mine, Active), and a story of mine.</summary>
    private async Task<(DetailNode Detail, Guid SprintId, ItemNode Feature, ItemNode MyBug, ItemNode OtherBug, ItemNode Story)> SeedAsync(string user)
    {
        await AuthAsync(user);
        var detail = await CreateProjectAsync("PAN");
        var me = (await GetAsync<MeNode>("/api/v1/identity/me")).Id;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var sprint = await SendAsync<IdNode>(HttpMethod.Post, $"{Url}/PAN/iterations",
            new { name = "Sprint 1", startDate = today.AddDays(-1), endDate = today.AddDays(7) });
        await SendAsync<IdNode>(HttpMethod.Post, $"{Url}/PAN/iterations/{sprint.Id}/start", new { });

        Guid Type(string name) => detail.Types.Single(t => t.Name == name).Id;
        Guid State(string type, string name) => detail.Types.Single(t => t.Name == type).States.Single(s => s.Name == name).Id;
        var feature = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items",
            new { itemTypeId = Type("Feature"), stateId = State("Feature", "Active"), title = "Checkout" });
        var myBug = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items", new
        {
            itemTypeId = Type("Bug"), parentId = feature.Id, stateId = State("Bug", "Active"), title = "Login fails", assigneeId = me,
            priority = 1, remainingWork = 3, iterationId = sprint.Id,
        });
        var otherBug = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items",
            new { itemTypeId = Type("Bug"), parentId = feature.Id, title = "Slow page", priority = 2, remainingWork = 5, iterationId = sprint.Id });
        var story = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items",
            new { itemTypeId = Type("User Story"), stateId = State("User Story", "Active"), title = "Sign up", assigneeId = me, priority = 2 });
        return (detail, sprint.Id, feature, myBug, otherBug, story);
    }

    [Fact]
    public async Task The_goal_query_runs_the_same_as_a_tree_as_text_and_saved()
    {
        var (_, _, _, myBug, _, _) = await SeedAsync("query1");

        var byText = await SendAsync<ResultNode>(HttpMethod.Post, $"{Url}/PAN/query", new { text = Goal });
        var parsed = await SendAsync<ParsedNode>(HttpMethod.Post, $"{Url}/PAN/query/parse", new { text = Goal });
        var byTree = await SendAsync<ResultNode>(HttpMethod.Post, $"{Url}/PAN/query", new { query = parsed.Query });
        Assert.Equal([myBug.Key], byText.Rows.Select(r => r.Key));
        Assert.Equal(byText.Rows.Select(r => r.Key), byTree.Rows.Select(r => r.Key));
        Assert.Equal(Goal, byTree.Text);
        Assert.Equal(Goal, (await SendAsync<FormattedNode>(HttpMethod.Post, $"{Url}/PAN/query/format", new { query = parsed.Query })).Text);

        var saved = await SendAsync<SavedNode>(HttpMethod.Post, $"{Url}/PAN/queries",
            new { name = "My open bugs in the current sprint", query = parsed.Query, isShared = false });
        var list = await GetAsync<IReadOnlyList<SavedNode>>($"{Url}/PAN/queries");
        var listed = Assert.Single(list);
        Assert.True(listed.IsMine);
        var bySaved = await SendAsync<ResultNode>(HttpMethod.Post, $"{Url}/PAN/query", new { query = listed.Query });
        Assert.Equal(byText.Rows.Select(r => r.Key), bySaved.Rows.Select(r => r.Key));
        Assert.Equal(saved.Id, listed.Id);

        // Exactly one of query and text; errors name what is wrong.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.PostAsJsonAsync($"{Url}/PAN/query", new { })).StatusCode);
        var syntax = await ErrorAsync(await _client.PostAsJsonAsync($"{Url}/PAN/query/parse", new { text = "title = 'open" }));
        Assert.Equal("Queries.Syntax", syntax.GetProperty("errorCode").GetString());
        Assert.Contains("9", syntax.GetProperty("errorMessage").GetString());
        var invalid = await ErrorAsync(await _client.PostAsJsonAsync($"{Url}/PAN/query", new { text = "priority = high" }));
        Assert.Equal("Queries.Invalid", invalid.GetProperty("errorCode").GetString());
        Assert.Contains("priority = high", invalid.GetProperty("errorMessage").GetString());
    }

    [Fact]
    public async Task Group_by_sums_tree_mode_and_was_ever()
    {
        var (detail, sprintId, feature, myBug, otherBug, story) = await SeedAsync("query2");

        var grouped = await SendAsync<ResultNode>(HttpMethod.Post, $"{Url}/PAN/query", new
        {
            query = new { filter = new { field = "type", op = "eq", value = "Bug" }, columns = new[] { "key", "state", "remainingWork" }, groupBy = "state" },
        });
        Assert.Equal(8m, grouped.Groups!.Sum(g => g.Sums["remainingWork"]));
        Assert.Equal(3m, grouped.Groups!.Single(g => g.Value == "Active").Sums["remainingWork"]);
        Assert.Equal(1, grouped.Groups!.Single(g => g.Value == "New").Count);
        Assert.Equal(2, grouped.Total);
        Assert.False(grouped.Truncated);

        var tree = await SendAsync<ResultNode>(HttpMethod.Post, $"{Url}/PAN/query", new
        {
            query = new { filter = new { field = "type", op = "eq", value = "Bug" }, mode = "tree" },
        });
        Assert.Equal([feature.Key, myBug.Key, otherBug.Key], tree.Rows.Select(r => r.Key));
        Assert.Equal([false, true, true], tree.Rows.Select(r => r.Matched));
        Assert.Equal(feature.Id, tree.Rows[1].ParentId);

        // The other bug goes New → Active: it was ever New, the bug created Active never was.
        var bug = detail.Types.Single(t => t.Name == "Bug");
        await SendAsync<ItemNode>(HttpMethod.Put, $"{Url}/items/{otherBug.Key}", new
        {
            version = otherBug.Version, itemTypeId = bug.Id, parentId = feature.Id, stateId = bug.States.Single(s => s.Name == "Active").Id,
            title = "Slow page", priority = 2, remainingWork = 5, iterationId = sprintId,
        });
        var everNew = await SendAsync<ResultNode>(HttpMethod.Post, $"{Url}/PAN/query", new { text = "type = Bug and state was ever New" });
        Assert.Equal([otherBug.Key], everNew.Rows.Select(r => r.Key));
        var changed = await SendAsync<ResultNode>(HttpMethod.Post, $"{Url}/PAN/query", new { text = "state changed since @today and type = Bug" });
        Assert.Equal([myBug.Key, otherBug.Key], changed.Rows.Select(r => r.Key));
        Assert.DoesNotContain(story.Key, everNew.Rows.Select(r => r.Key));
    }

    [Fact]
    public async Task Only_the_owner_changes_a_saved_query_and_others_see_it_when_shared()
    {
        var (detail, _, _, _, _, _) = await SeedAsync("query-owner");
        var query = new { filter = new { field = "assignee", op = "eq", value = "@me" } };
        var shared = await SendAsync<SavedNode>(HttpMethod.Post, $"{Url}/PAN/queries", new { name = "Mine", query, isShared = true });
        var personal = await SendAsync<SavedNode>(HttpMethod.Post, $"{Url}/PAN/queries", new { name = "Private", query, isShared = false });
        Assert.Equal(HttpStatusCode.Conflict,
            (await _client.PostAsJsonAsync($"{Url}/PAN/queries", new { name = "mine", query, isShared = false })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Url}/PAN/queries", new { name = "Bad", query = new { filter = new { field = "nope", op = "eq", value = 1 } }, isShared = false })).StatusCode);
        var renamed = await SendAsync<SavedNode>(HttpMethod.Put, $"{Url}/PAN/queries/{shared.Id}", new { name = "Mine (all)", query, isShared = true });
        Assert.Equal("Mine (all)", renamed.Name);

        await AuthAsync("query-reader");
        await AddMemberAsync(detail.Project.Id, "reader");
        var list = await GetAsync<IReadOnlyList<SavedNode>>($"{Url}/PAN/queries");
        var visible = Assert.Single(list);
        Assert.Equal(shared.Id, visible.Id);
        Assert.False(visible.IsMine);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await _client.PutAsJsonAsync($"{Url}/PAN/queries/{shared.Id}", new { name = "Taken", query, isShared = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.DeleteAsync($"{Url}/PAN/queries/{shared.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PutAsJsonAsync($"{Url}/PAN/queries/{personal.Id}", new { name = "Taken", query, isShared = true })).StatusCode);

        // A reader saves their own query.
        await SendAsync<SavedNode>(HttpMethod.Post, $"{Url}/PAN/queries", new { name = "Mine", query, isShared = false });
        Assert.Equal(2, (await GetAsync<IReadOnlyList<SavedNode>>($"{Url}/PAN/queries")).Count);
    }

    [Fact]
    public async Task A_board_filter_hides_cards_and_style_rules_color_them()
    {
        var (_, _, _, myBug, otherBug, story) = await SeedAsync("query-board");
        var boardId = (await GetAsync<IReadOnlyList<SummaryNode>>($"{Url}/PAN/boards")).Single(b => b.Name == "Stories").Id;
        var boardUrl = $"{Url}/PAN/boards/{boardId}";

        var board = await SendAsync<BoardNode>(HttpMethod.Put, boardUrl, new
        {
            name = "Stories", cardFields = new[] { "id" },
            filter = new { field = "assignee", op = "eq", value = "@me" },
            styleRules = new[] { new { filter = new { field = "priority", op = "eq", value = 1 }, color = "#e53935" } },
        });
        Assert.Equal([myBug.Key, story.Key], board.Cards.Select(c => c.Key).Order());
        Assert.Equal("#E53935", board.Cards.Single(c => c.Key == myBug.Key).StyleColor);
        Assert.Null(board.Cards.Single(c => c.Key == story.Key).StyleColor);
        Assert.NotNull(board.Filter);
        Assert.Single(board.StyleRules);

        board = await GetAsync<BoardNode>(boardUrl);
        Assert.DoesNotContain(otherBug.Key, board.Cards.Select(c => c.Key));
        Assert.Equal("#E53935", board.Cards.Single(c => c.Key == myBug.Key).StyleColor);

        var badColor = await ErrorAsync(await _client.PutAsJsonAsync(boardUrl, new
        {
            name = "Stories", styleRules = new[] { new { filter = new { field = "priority", op = "eq", value = 1 }, color = "red" } },
        }));
        Assert.Equal("Boards.InvalidStyleRule", badColor.GetProperty("errorCode").GetString());
        var badFilter = await ErrorAsync(await _client.PutAsJsonAsync(boardUrl, new { name = "Stories", filter = new { field = "nope", op = "eq", value = 1 } }));
        Assert.Equal("Queries.Invalid", badFilter.GetProperty("errorCode").GetString());

        // Clearing the filter brings every card back.
        board = await SendAsync<BoardNode>(HttpMethod.Put, boardUrl, new { name = "Stories" });
        Assert.Equal(3, board.Cards.Count);
        Assert.Null(board.Filter);
        Assert.Empty(board.StyleRules);
    }

    [Fact]
    public async Task Area_release_and_links_are_query_fields()
    {
        var (_, _, feature, myBug, otherBug, story) = await SeedAsync("query-links");
        var web = await SendAsync<IdNode>(HttpMethod.Post, $"{Url}/PAN/areas", new { name = "Web" });
        var login = await SendAsync<IdNode>(HttpMethod.Post, $"{Url}/PAN/areas", new { parentId = web.Id, name = "Login" });
        var v1 = await SendAsync<IdNode>(HttpMethod.Post, $"{Url}/PAN/releases", new { name = "v1.0" });
        var detail = await GetAsync<DetailNode>($"{Url}/PAN");
        var task = detail.Types.Single(t => t.Name == "Task").Id;
        var inArea = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items", new { itemTypeId = task, title = "Form", areaId = login.Id, releaseId = v1.Id });

        // My bug blocks the other bug; the story is related to my bug (stored once, from the story).
        await SendAsync<JsonElement>(HttpMethod.Post, $"{Url}/items/{myBug.Key}/links", new { kind = "blocks", targetKey = otherBug.Key });
        await SendAsync<JsonElement>(HttpMethod.Post, $"{Url}/items/{story.Key}/links", new { kind = "related", targetKey = myBug.Key });

        async Task<IEnumerable<string>> Keys(string text) =>
            (await SendAsync<ResultNode>(HttpMethod.Post, $"{Url}/PAN/query", new { text })).Rows.Select(r => r.Key);
        Assert.Equal([inArea.Key], await Keys("area under Web"));
        Assert.Equal([inArea.Key], await Keys("release = 'v1.0'"));
        Assert.Equal([myBug.Key], await Keys("linked:blocks matches (title = 'Slow page')"));
        Assert.Equal([otherBug.Key], await Keys($"linked:blocked-by matches (key = {myBug.Key})"));
        Assert.Equal([myBug.Key], await Keys($"linked:related matches (key = {story.Key})"));
        Assert.Equal([story.Key], await Keys($"linked:related matches (key = {myBug.Key})"));
        Assert.DoesNotContain(feature.Key, await Keys("linked:related matches ()"));

        // An editor's half-filled condition formats instead of failing.
        var half = await SendAsync<FormattedNode>(HttpMethod.Post, $"{Url}/PAN/query/format",
            new { query = new { filter = new { and = new object[] { new { field = "type", op = "eq", value = (string?)null }, new { field = "children", op = "match", value = new { and = Array.Empty<object>() } } } } } });
        Assert.Equal("type = \"\" and children matches ()", half.Text);
    }

    [Fact]
    public async Task A_moved_card_comes_back_with_its_style_color()
    {
        var (detail, _, _, _, _, story) = await SeedAsync("query-move");
        var boardId = (await GetAsync<IReadOnlyList<SummaryNode>>($"{Url}/PAN/boards")).Single(b => b.Name == "Stories").Id;
        var boardUrl = $"{Url}/PAN/boards/{boardId}";
        var board = await SendAsync<BoardNode>(HttpMethod.Put, boardUrl, new
        {
            name = "Stories",
            styleRules = new[] { new { filter = new { field = "state", op = "eq", value = "Resolved" }, color = "#00aa00" } },
        });
        Assert.Null(board.Cards.Single(c => c.Key == story.Key).StyleColor);
        var resolved = board.Columns.Single(c => c.Name == "Resolved").Id;

        var moved = await SendAsync<CardNode>(HttpMethod.Post, $"{boardUrl}/move", new { itemId = story.Id, version = story.Version, columnId = resolved });
        Assert.Equal("#00AA00", moved.StyleColor);
    }

    private static async Task<JsonElement> ErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task AddMemberAsync(Guid projectId, string role)
    {
        var me = await GetAsync<MeNode>("/api/v1/identity/me");
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("INSERT INTO projects.prj002_member (project_id, user_id, role) VALUES ($1, $2, $3)", conn);
        cmd.Parameters.AddWithValue(projectId);
        cmd.Parameters.AddWithValue(me.Id);
        cmd.Parameters.AddWithValue(role);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<DetailNode> CreateProjectAsync(string key)
    {
        var response = await _client.PostAsJsonAsync(Url, new { key, name = "Pandora", template = "agile" });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await GetAsync<DetailNode>($"{Url}/{key}");
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object body) =>
        await ReadAsync<T>(await _client.SendAsync(new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) }));

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private sealed record Envelope<T>(T Data);
    private sealed record MeNode(Guid Id);
    private sealed record IdNode(Guid Id);
    private sealed record ProjectNode(Guid Id, string Key);
    private sealed record StateNode(Guid Id, string Name);
    private sealed record TypeNode(Guid Id, string Name, IReadOnlyList<StateNode> States);
    private sealed record DetailNode(ProjectNode Project, IReadOnlyList<TypeNode> Types);
    private sealed record ItemNode(Guid Id, string Key, int Version);
    private sealed record RowNode(Guid Id, string Key, Guid? ParentId, bool Matched, Dictionary<string, JsonElement> Values);
    private sealed record GroupNode(string? Value, int Count, Dictionary<string, decimal> Sums);
    private sealed record ResultNode(JsonElement Query, string Text, IReadOnlyList<RowNode> Rows, IReadOnlyList<GroupNode>? Groups, int Total, bool Truncated);
    private sealed record ParsedNode(JsonElement Query);
    private sealed record FormattedNode(string Text);
    private sealed record SavedNode(Guid Id, string Name, JsonElement Query, bool IsShared, bool IsMine);
    private sealed record SummaryNode(Guid Id, string Name);
    private sealed record CardNode(string Key, string? StyleColor);
    private sealed record ColumnNode(Guid Id, string Name);
    private sealed record BoardNode(IReadOnlyList<ColumnNode> Columns, IReadOnlyList<CardNode> Cards, JsonElement? Filter, IReadOnlyList<JsonElement> StyleRules);
}
