using System.Net;
using System.Net.Http.Json;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>
/// Covers the Projects J3 kanban boards end to end: default boards, the "Rollout" board whose two leaves share
/// Resolved, moving cards through the workflow, lanes, and who may edit a board.
/// </summary>
[Collection("Integration")]
public sealed class BoardsTests : IAsyncLifetime
{
    private const string Url = "/api/v1/projects";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public BoardsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Default_boards_come_with_the_project_new_levels_and_old_projects()
    {
        await AuthAsync("board1");
        var detail = await CreateProjectAsync("PAN");

        var boards = await GetAsync<IReadOnlyList<SummaryNode>>($"{Url}/PAN/boards");
        Assert.Equal(["Epics", "Features", "Stories", "Tasks"], boards.Where(b => b.Kind == "kanban").Select(b => b.Name));
        Assert.All(boards.Where(b => b.Kind == "kanban"), b => Assert.True(b.IsDefault));
        // The sprint board (J4) comes on the first read, on the requirement level, and cannot be deleted.
        var sprintBoard = Assert.Single(boards, b => b.Kind == "sprint");
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"{Url}/PAN/boards/{sprintBoard.Id}")).StatusCode);

        // A new level gets its board at once, with columns waiting for its types' states.
        var level = await SendAsync<LevelNode>(HttpMethod.Post, $"{Url}/PAN/process/levels", new { name = "Initiatives" });
        boards = await GetAsync<IReadOnlyList<SummaryNode>>($"{Url}/PAN/boards");
        var initiatives = await GetAsync<BoardNode>($"{Url}/PAN/boards/{boards.Single(b => b.BacklogLevelId == level.Id).Id}");
        Assert.Equal(["New", "Active", "Resolved", "Closed"], initiatives.Columns.Select(c => c.Name));
        Assert.Empty(initiatives.UnmappedStates);

        // A project from before boards gets them on the first read of the list.
        await ExecuteSqlAsync("DELETE FROM projects.prj016_board");
        boards = await GetAsync<IReadOnlyList<SummaryNode>>($"{Url}/PAN/boards");
        Assert.Equal(["Epics", "Features", "Initiatives", "Stories", "Tasks"], boards.Where(b => b.Kind == "kanban").Select(b => b.Name));
        Assert.Single(boards, b => b.Kind == "sprint");
        Assert.Equal(boards.Count, (await GetAsync<IReadOnlyList<SummaryNode>>($"{Url}/PAN/boards")).Count);

        // Extra boards go; the default one stays.
        var stories = detail.Levels.Single(l => l.Kind == "requirement");
        var extra = await SendAsync<BoardNode>(HttpMethod.Post, $"{Url}/PAN/boards", new { backlogLevelId = stories.Id, name = "Triage" });
        Assert.False(extra.IsDefault);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"{Url}/PAN/boards/{boards.Single(b => b.Name == "Stories").Id}")).StatusCode);
        Assert.True((await _client.DeleteAsync($"{Url}/PAN/boards/{extra.Id}")).IsSuccessStatusCode);
    }

    [Fact]
    public async Task The_rollout_board_shares_resolved_between_two_leaves()
    {
        await AuthAsync("board2");
        var detail = await CreateProjectAsync("PAN");
        var stories = detail.Levels.Single(l => l.Kind == "requirement");
        var story = detail.Types.Single(t => t.Name == "User Story");
        var bug = detail.Types.Single(t => t.Name == "Bug");
        Guid State(TypeNode type, string name) => type.States.Single(s => s.Name == name).Id;

        // Rollout › Production release / Deploying + Post-release monitoring, both on Resolved.
        var board = await SendAsync<BoardNode>(HttpMethod.Post, $"{Url}/PAN/boards", new { backlogLevelId = stories.Id, name = "Rollout" });
        var boardUrl = $"{Url}/PAN/boards/{board.Id}";
        var release = board.Columns.Single(c => c.Name == "Resolved");
        board = await SendAsync<BoardNode>(HttpMethod.Put, $"{boardUrl}/columns/{release.Id}", new { name = "Production release", wipLimit = 5 });
        board = await SendAsync<BoardNode>(HttpMethod.Post, $"{boardUrl}/columns", new { parentId = release.Id, name = "Deploying" });
        board = await SendAsync<BoardNode>(HttpMethod.Post, $"{boardUrl}/columns",
            new { parentId = release.Id, name = "Post-release monitoring", definitionOfDone = "No alerts for a day" });
        var monitoringId = Leaf(board, "Post-release monitoring").Id;
        board = await SendAsync<BoardNode>(HttpMethod.Put, $"{boardUrl}/columns/{monitoringId}/states", new[]
        {
            new { itemTypeId = story.Id, stateId = State(story, "Resolved") },
            new { itemTypeId = bug.Id, stateId = State(bug, "Resolved") },
        });
        var group = board.Columns.Single(c => c.Name == "Production release");
        Assert.False(group.IsLeaf);
        Assert.Equal(["Deploying", "Post-release monitoring"], group.Children.Select(c => c.Name));
        Assert.All(group.Children, c => Assert.Equal(2, c.Mappings.Count));
        Assert.Empty(board.UnmappedStates);

        var item = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items", new { itemTypeId = story.Id, title = "Ship boards" });
        board = await GetAsync<BoardNode>(boardUrl);
        Assert.Equal(Leaf(board, "New").Id, board.Cards.Single().ColumnId);

        // New → Deploying changes the state like an edit.
        var card = await MoveAsync(board.Id, item.Id, item.Version, Leaf(board, "Deploying").Id);
        Assert.Equal(State(story, "Resolved"), card.StateId);
        Assert.Equal(item.Version + 1, card.Version);

        // Deploying → Post-release monitoring keeps the state and the version; the history records the column.
        var moved = await MoveAsync(board.Id, item.Id, card.Version, monitoringId);
        Assert.Equal(card.Version, moved.Version);
        Assert.Equal(monitoringId, moved.ColumnId);
        board = await GetAsync<BoardNode>(boardUrl);
        Assert.Equal(monitoringId, board.Cards.Single().ColumnId);
        Assert.Equal(1, board.Columns.Single(c => c.Name == "Production release").CardCount);
        var history = await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{item.Key}/history");
        Assert.Contains(history, r => r.Changes.Any(c => c is { Field: "state", Old: "New", New: "Resolved" }));
        Assert.Contains(history, r => r.Changes.Any(c =>
            c.Field == $"board:{board.Id}" && c.Old == "Deploying" && c.New == "Post-release monitoring"));

        // The default Stories board places the same card in its own Resolved leaf.
        var defaults = await GetAsync<IReadOnlyList<SummaryNode>>($"{Url}/PAN/boards");
        var storiesBoard = await GetAsync<BoardNode>($"{Url}/PAN/boards/{defaults.Single(b => b.Name == "Stories").Id}");
        Assert.Equal(Leaf(storiesBoard, "Resolved").Id, storiesBoard.Cards.Single().ColumnId);

        // The workflow decides: Resolved → Closed takes one of its reasons (or none), and nothing leaves Closed.
        await SendAsync<object>(HttpMethod.Put, $"{Url}/PAN/process/types/{story.Id}/transitions", new[]
        {
            new { fromStateId = State(story, "New"), toStateId = State(story, "Resolved"), reasons = Array.Empty<string>() },
            new { fromStateId = State(story, "Resolved"), toStateId = State(story, "Closed"), reasons = new[] { "Released" } },
        });
        var closed = Leaf(board, "Closed").Id;
        Assert.Equal(HttpStatusCode.Conflict, (await PostMoveAsync(board.Id, item.Id, moved.Version - 1, closed, null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostMoveAsync(board.Id, item.Id, moved.Version, closed, "Unknown")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostMoveAsync(board.Id, item.Id, moved.Version, group.Id, null)).StatusCode);
        var done = await MoveAsync(board.Id, item.Id, moved.Version, closed, "Released");
        Assert.Equal(State(story, "Closed"), done.StateId);
        Assert.Equal("Released", (await GetAsync<ItemNode>($"{Url}/items/{item.Key}")).Reason);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await PostMoveAsync(board.Id, item.Id, done.Version, Leaf(board, "New").Id, null)).StatusCode);
    }

    [Fact]
    public async Task Cards_of_a_deleted_lane_go_to_the_default_lane_and_only_admins_edit_boards()
    {
        await AuthAsync("board-owner");
        var detail = await CreateProjectAsync("PAN");
        var story = detail.Types.Single(t => t.Name == "User Story");
        var boardId = (await GetAsync<IReadOnlyList<SummaryNode>>($"{Url}/PAN/boards")).Single(b => b.Name == "Stories").Id;
        var boardUrl = $"{Url}/PAN/boards/{boardId}";
        var board = await SendAsync<BoardNode>(HttpMethod.Post, $"{boardUrl}/lanes", new { name = "Expedite" });
        var defaultLane = board.Lanes.Single(l => l.IsDefault);
        var expedite = board.Lanes.Single(l => !l.IsDefault);
        board = await SendAsync<BoardNode>(HttpMethod.Put, $"{boardUrl}/lanes/order", new { ids = new[] { expedite.Id, defaultLane.Id } });
        Assert.Equal(["Expedite", "Default"], board.Lanes.Select(l => l.Name));

        var item = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items", new { itemTypeId = story.Id, title = "Hotfix" });
        var card = await MoveAsync(boardId, item.Id, item.Version, Leaf(board, "Active").Id, laneId: expedite.Id);
        Assert.Equal(expedite.Id, card.LaneId);

        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"{boardUrl}/lanes/{defaultLane.Id}")).StatusCode);
        board = await ReadAsync<BoardNode>(await _client.DeleteAsync($"{boardUrl}/lanes/{expedite.Id}"));
        Assert.Equal(defaultLane.Id, board.Cards.Single().LaneId);
        Assert.Equal(Leaf(board, "Active").Id, board.Cards.Single().ColumnId);

        // A member moves cards but does not edit the board.
        await AuthAsync("board-member");
        await AddMemberAsync(detail.Project.Id, "member");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.PostAsJsonAsync($"{boardUrl}/lanes", new { name = "Mine" })).StatusCode);
        board = await GetAsync<BoardNode>(boardUrl);
        var current = board.Cards.Single();
        var back = await MoveAsync(boardId, item.Id, current.Version, Leaf(board, "New").Id);
        Assert.Equal(Leaf(board, "New").Id, back.ColumnId);
    }

    private static ColumnNode Leaf(BoardNode board, string name)
    {
        static IEnumerable<ColumnNode> All(IEnumerable<ColumnNode> columns) => columns.SelectMany(c => All(c.Children).Prepend(c));
        return All(board.Columns).Single(c => c.Name == name && c.IsLeaf);
    }

    private Task<HttpResponseMessage> PostMoveAsync(Guid boardId, Guid itemId, int version, Guid columnId, string? reason, Guid? laneId = null) =>
        _client.PostAsJsonAsync($"{Url}/PAN/boards/{boardId}/move", new { itemId, version, columnId, laneId, reason });

    private async Task<CardNode> MoveAsync(Guid boardId, Guid itemId, int version, Guid columnId, string? reason = null, Guid? laneId = null) =>
        await ReadAsync<CardNode>(await PostMoveAsync(boardId, itemId, version, columnId, reason, laneId));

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

    private async Task ExecuteSqlAsync(string sql)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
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
    private sealed record ProjectNode(Guid Id, string Key);
    private sealed record LevelNode(Guid Id, string Name, string Kind);
    private sealed record StateNode(Guid Id, string Name);
    private sealed record TypeNode(Guid Id, string Name, IReadOnlyList<StateNode> States);
    private sealed record DetailNode(ProjectNode Project, IReadOnlyList<LevelNode> Levels, IReadOnlyList<TypeNode> Types);
    private sealed record ItemNode(Guid Id, string Key, int Version, string? Reason);
    private sealed record SummaryNode(Guid Id, Guid BacklogLevelId, string Kind, string Name, bool IsDefault);
    private sealed record MappingNode(Guid ItemTypeId, Guid StateId);
    private sealed record ColumnNode(
        Guid Id, Guid? ParentId, string Name, bool IsLeaf, IReadOnlyList<MappingNode> Mappings, int CardCount, IReadOnlyList<ColumnNode> Children);
    private sealed record LaneNode(Guid Id, string Name, bool IsDefault);
    private sealed record CardNode(Guid ItemId, string Key, Guid StateId, Guid ColumnId, Guid LaneId, int Version);
    private sealed record BoardNode(
        Guid Id, string Name, bool IsDefault, IReadOnlyList<ColumnNode> Columns, IReadOnlyList<LaneNode> Lanes, IReadOnlyList<CardNode> Cards,
        IReadOnlyList<MappingNode> UnmappedStates);
    private sealed record ChangeNode(string Field, string? Old, string? New);
    private sealed record RevisionNode(IReadOnlyList<ChangeNode> Changes);
}
