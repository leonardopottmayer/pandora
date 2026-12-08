using System.Net;
using System.Net.Http.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>
/// Covers the Projects J4 planning end to end: ranks and backlogs, the iteration tree, and a sprint planned against
/// capacity, run on the sprint board and closed, moving what was left.
/// </summary>
[Collection("Integration")]
public sealed class PlanningTests : IAsyncLifetime
{
    private const string Url = "/api/v1/projects";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public PlanningTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task New_items_are_appended_and_rank_reorders_the_backlog()
    {
        await AuthAsync("rank1");
        var detail = await CreateProjectAsync("PAN");
        var stories = detail.Levels.Single(l => l.Kind == "requirement");
        var story = detail.Types.Single(t => t.Name == "User Story");
        var a = await CreateItemAsync("PAN", story.Id, "A");
        var b = await CreateItemAsync("PAN", story.Id, "B");
        var c = await CreateItemAsync("PAN", story.Id, "C");
        Assert.True(string.CompareOrdinal(a.Rank, b.Rank) < 0 && string.CompareOrdinal(b.Rank, c.Rank) < 0);
        Assert.Equal(["A", "B", "C"], await BacklogTitlesAsync(stories.Id));

        // C right after A; then B right before A; then A between B and C, both neighbours given.
        await RankAsync(c.Key, afterKey: a.Key);
        Assert.Equal(["A", "C", "B"], await BacklogTitlesAsync(stories.Id));
        await RankAsync(b.Key, beforeKey: a.Key);
        Assert.Equal(["B", "A", "C"], await BacklogTitlesAsync(stories.Id));
        await RankAsync(c.Key, afterKey: b.Key, beforeKey: a.Key);
        Assert.Equal(["B", "C", "A"], await BacklogTitlesAsync(stories.Id));

        // Ordering is no field change: same version, no history.
        var moved = await GetItemAsync(c.Key);
        Assert.Equal(c.Version, moved.Version);
        Assert.Single(await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{c.Key}/history"));

        // Neighbours from another project, none at all, or out of order are refused.
        var other = await CreateProjectAsync("OTH");
        var foreign = await CreateItemAsync("OTH", other.Types.Single(t => t.Name == "User Story").Id, "Elsewhere");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostRankAsync(a.Key, foreign.Key, null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostRankAsync(a.Key, null, null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostRankAsync(a.Key, c.Key, b.Key)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostRankAsync(a.Key, a.Key, null)).StatusCode);
    }

    [Fact]
    public async Task The_iteration_tree_moves_and_deletes_with_its_items()
    {
        await AuthAsync("tree1");
        var detail = await CreateProjectAsync("PAN");
        var story = detail.Types.Single(t => t.Name == "User Story");
        var year = await SendAsync<IterationNode>(HttpMethod.Post, $"{Url}/PAN/iterations", new { name = "2026" });
        var quarter = await SendAsync<IterationNode>(HttpMethod.Post, $"{Url}/PAN/iterations", new { parentId = year.Id, name = "Q4" });
        var sprint = await SendAsync<IterationNode>(HttpMethod.Post, $"{Url}/PAN/iterations",
            new { parentId = quarter.Id, name = "Sprint 23", startDate = "2026-12-07", endDate = "2026-12-18" });
        Assert.Equal("2026 › Q4 › Sprint 23", sprint.Path);
        Assert.True(sprint.IsSprint);
        Assert.Equal("planned", sprint.State);
        Assert.False(year.IsSprint);

        // Sibling names are unique ignoring case; dates come in pairs; nothing goes under itself.
        Assert.Equal(HttpStatusCode.Conflict,
            (await _client.PostAsJsonAsync($"{Url}/PAN/iterations", new { parentId = year.Id, name = "q4" })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Url}/PAN/iterations", new { name = "Half", startDate = "2026-12-07" })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Url}/PAN/iterations/{year.Id}/move", new { parentId = sprint.Id, position = 0 })).StatusCode);

        // Q4 to the top, first.
        var tree = await SendAsync<IReadOnlyList<IterationNode>>(HttpMethod.Post, $"{Url}/PAN/iterations/{quarter.Id}/move", new { position = 0 });
        Assert.Equal(["Q4", "2026"], tree.Select(n => n.Name));
        Assert.Equal("Q4 › Sprint 23", tree[0].Children.Single().Path);

        // An item planned in the sprint shows the path in its history.
        var item = await CreateItemAsync("PAN", story.Id, "Planned", sprint.Id);
        Assert.Equal(sprint.Id, item.IterationId);
        var history = await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{item.Key}/history");
        Assert.Contains(history.Single().Changes, c => c is { Field: "iteration", Old: null, New: "Q4 › Sprint 23" });

        // Deleting Q4 takes Sprint 23 with it; the item goes back to the backlog, with a history entry.
        Assert.True((await _client.DeleteAsync($"{Url}/PAN/iterations/{quarter.Id}")).IsSuccessStatusCode);
        tree = await GetAsync<IReadOnlyList<IterationNode>>($"{Url}/PAN/iterations");
        Assert.Equal(["2026"], tree.Select(n => n.Name));
        Assert.Equal(0, tree.Single().Position);
        var after = await GetItemAsync(item.Key);
        Assert.Null(after.IterationId);
        Assert.Equal(item.Version + 1, after.Version);
        history = await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{item.Key}/history");
        Assert.Contains(history, r => r.Changes.Any(c => c is { Field: "iteration", Old: "Q4 › Sprint 23", New: null }));
    }

    [Fact]
    public async Task A_sprint_is_planned_against_capacity_run_on_its_board_and_closed()
    {
        await AuthAsync("sprint1");
        var me = (await GetAsync<MeNode>("/api/v1/identity/me")).Id;
        var detail = await CreateProjectAsync("PAN");
        var stories = detail.Levels.Single(l => l.Kind == "requirement");
        var story = detail.Types.Single(t => t.Name == "User Story");

        // Sprint 1: two weeks, Wednesday the 9th off for the team; Sprint 2 after it.
        var sprint1 = await SendAsync<IterationNode>(HttpMethod.Post, $"{Url}/PAN/iterations",
            new { name = "Sprint 1", startDate = "2026-12-07", endDate = "2026-12-18", goal = "Ship planning" });
        sprint1 = await SendAsync<IterationNode>(HttpMethod.Put, $"{Url}/PAN/iterations/{sprint1.Id}",
            new { name = "Sprint 1", startDate = "2026-12-07", endDate = "2026-12-18", goal = "Ship planning", daysOff = new[] { "2026-12-09" } });
        var sprint2 = await SendAsync<IterationNode>(HttpMethod.Post, $"{Url}/PAN/iterations",
            new { name = "Sprint 2", startDate = "2026-12-21", endDate = "2027-01-01" });

        // Capacity for the creator: 6 h a day, off on the 10th as well.
        var members = await GetAsync<IReadOnlyList<MemberNode>>($"{Url}/PAN/members");
        Assert.Equal(me, members.Single(m => m.IsMe).UserId);
        Assert.Equal("admin", members.Single().Role);
        var sprint = await SendAsync<SprintNode>(HttpMethod.Put, $"{Url}/PAN/iterations/{sprint1.Id}/capacity",
            new[] { new { userId = me, hoursPerDay = 6m, daysOff = new[] { "2026-12-10" } } });
        Assert.Equal(9, sprint.WorkingDays);
        Assert.Equal(48m, sprint.Capacity.Single().CapacityHours);
        Assert.Equal(48m, sprint.TotalCapacityHours);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.PutAsJsonAsync($"{Url}/PAN/iterations/{sprint1.Id}/capacity",
            new[] { new { userId = Guid.NewGuid(), hoursPerDay = 6m, daysOff = Array.Empty<string>() } })).StatusCode);

        // Three stories in the sprint, one outside.
        var s1 = await CreateItemAsync("PAN", story.Id, "S1", sprint1.Id, remainingWork: 5, storyPoints: 3, assigneeId: me);
        var s2 = await CreateItemAsync("PAN", story.Id, "S2", sprint1.Id, remainingWork: 3, storyPoints: 2);
        var s3 = await CreateItemAsync("PAN", story.Id, "S3", sprint1.Id, remainingWork: 2, storyPoints: 1, assigneeId: me);
        var outside = await CreateItemAsync("PAN", story.Id, "Outside");

        sprint = await GetAsync<SprintNode>($"{Url}/PAN/iterations/{sprint1.Id}/sprint");
        Assert.Equal(["S1", "S2", "S3"], sprint.Items.Select(i => i.Title));
        Assert.Equal(7m, sprint.Planned.Single(p => p.UserId == me).RemainingWork);
        Assert.Equal(3m, sprint.Planned.Single(p => p.UserId == null).RemainingWork);
        Assert.Equal(10m, sprint.TotalRemainingWork);
        Assert.Equal(6m, sprint.TotalStoryPoints);
        Assert.Equal("Ship planning", sprint.Iteration.Goal);

        // Start it, once.
        var started = await SendAsync<IterationNode>(HttpMethod.Post, $"{Url}/PAN/iterations/{sprint1.Id}/start", new { });
        Assert.Equal("active", started.State);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsJsonAsync($"{Url}/PAN/iterations/{sprint1.Id}/start", new { })).StatusCode);

        // The sprint board shows only the sprint's items, and none without a sprint.
        var boards = await GetAsync<IReadOnlyList<SummaryNode>>($"{Url}/PAN/boards");
        var sprintBoard = boards.Single(b => b.Kind == "sprint");
        Assert.Equal(stories.Id, sprintBoard.BacklogLevelId);
        var boardUrl = $"{Url}/PAN/boards/{sprintBoard.Id}";
        Assert.Empty((await GetAsync<BoardNode>(boardUrl)).Cards);
        var board = await GetAsync<BoardNode>($"{boardUrl}?iterationId={sprint1.Id}");
        Assert.Equal(["S1", "S2", "S3"], board.Cards.Select(c => c.Title));
        Assert.DoesNotContain(board.Cards, c => c.ItemId == outside.Id);

        // S1 to Closed, placed after S3 in the same call.
        var closedLeaf = board.Columns.Single(c => c.Name == "Closed").Id;
        var moveResponse = await _client.PostAsJsonAsync($"{boardUrl}/move",
            new { itemId = s1.Id, version = s1.Version, columnId = closedLeaf, afterItemId = s3.Id });
        var card = await ReadAsync<CardNode>(moveResponse);
        Assert.Equal(closedLeaf, card.ColumnId);
        Assert.True(string.CompareOrdinal(s3.Rank, card.Rank) < 0);
        board = await GetAsync<BoardNode>($"{boardUrl}?iterationId={sprint1.Id}");
        Assert.Equal(["S2", "S3", "S1"], board.Cards.Select(c => c.Title));

        // The backlog hides the completed S1 unless asked; "none" keeps the items in no iteration.
        Assert.DoesNotContain("S1", await BacklogTitlesAsync(stories.Id));
        Assert.Contains("S1", await BacklogTitlesAsync(stories.Id, "showCompleted=true"));
        Assert.Equal(["Outside"], await BacklogTitlesAsync(stories.Id, "iterationId=none"));

        // Close it: S2 and S3 move to Sprint 2 with history; S1 stays.
        var closed = await SendAsync<CloseNode>(HttpMethod.Post, $"{Url}/PAN/iterations/{sprint1.Id}/close", new { moveTo = sprint2.Id });
        Assert.Equal(2, closed.Moved);
        Assert.Equal(sprint1.Id, (await GetItemAsync(s1.Key)).IterationId);
        var s2After = await GetItemAsync(s2.Key);
        Assert.Equal(sprint2.Id, s2After.IterationId);
        Assert.Equal(sprint2.Id, (await GetItemAsync(s3.Key)).IterationId);
        var history = await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{s2.Key}/history");
        Assert.Contains(history, r => r.Changes.Any(c => c is { Field: "iteration", Old: "Sprint 1", New: "Sprint 2" }));
        var tree = await GetAsync<IReadOnlyList<IterationNode>>($"{Url}/PAN/iterations");
        Assert.Equal("closed", tree.Single(n => n.Id == sprint1.Id).State);

        // A closed sprint takes no items and no more closing; Sprint 2 cannot send its items to it.
        var refused = await _client.PutAsJsonAsync($"{Url}/items/{s2.Key}", new
        {
            version = s2After.Version, itemTypeId = s2After.ItemTypeId, stateId = s2After.StateId, title = "S2",
            tags = Array.Empty<string>(), iterationId = sprint1.Id,
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Contains("Iterations.Closed", await refused.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsJsonAsync($"{Url}/PAN/iterations/{sprint1.Id}/close", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Url}/PAN/iterations/{sprint2.Id}/close", new { moveTo = sprint1.Id })).StatusCode);
    }

    private async Task<IReadOnlyList<string>> BacklogTitlesAsync(Guid levelId, string? query = null) =>
        [.. (await GetAsync<BacklogNode>($"{Url}/PAN/backlogs/{levelId}{(query is null ? "" : "?" + query)}")).Items.Select(i => i.Title)];

    private Task<HttpResponseMessage> PostRankAsync(string key, string? afterKey, string? beforeKey) =>
        _client.PostAsJsonAsync($"{Url}/items/{key}/rank", new { afterKey, beforeKey });

    private async Task RankAsync(string key, string? afterKey = null, string? beforeKey = null) =>
        await ReadAsync<RankNode>(await PostRankAsync(key, afterKey, beforeKey));

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<DetailNode> CreateProjectAsync(string key)
    {
        var response = await _client.PostAsJsonAsync(Url, new { key, name = "Pandora", template = "agile" });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await GetAsync<DetailNode>($"{Url}/{key}");
    }

    private async Task<ItemNode> CreateItemAsync(
        string projectKey, Guid typeId, string title, Guid? iterationId = null, decimal? remainingWork = null, decimal? storyPoints = null,
        Guid? assigneeId = null) =>
        await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/{projectKey}/items",
            new { itemTypeId = typeId, title, iterationId, remainingWork, storyPoints, assigneeId });

    private Task<ItemNode> GetItemAsync(string key) => GetAsync<ItemNode>($"{Url}/items/{key}");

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
    private sealed record LevelNode(Guid Id, string Name, string Kind);
    private sealed record TypeNode(Guid Id, string Name);
    private sealed record DetailNode(IReadOnlyList<LevelNode> Levels, IReadOnlyList<TypeNode> Types);
    private sealed record ItemNode(Guid Id, string Key, Guid ItemTypeId, Guid StateId, int Version, string Rank, Guid? IterationId);
    private sealed record RankNode(string Rank);
    private sealed record ChangeNode(string Field, string? Old, string? New);
    private sealed record RevisionNode(IReadOnlyList<ChangeNode> Changes);
    private sealed record IterationNode(
        Guid Id, Guid? ParentId, string Name, string? Goal, string State, int Position, string Path, bool IsSprint,
        IReadOnlyList<IterationNode> Children);
    private sealed record BacklogItemNode(Guid Id, string Title, string Rank);
    private sealed record BacklogNode(Guid LevelId, IReadOnlyList<BacklogItemNode> Items);
    private sealed record MemberNode(Guid UserId, string Role, bool IsMe);
    private sealed record CapacityNode(Guid UserId, decimal HoursPerDay, decimal CapacityHours);
    private sealed record PlannedNode(Guid? UserId, decimal RemainingWork);
    private sealed record SprintNode(
        IterationNode Iteration, int WorkingDays, IReadOnlyList<CapacityNode> Capacity, IReadOnlyList<PlannedNode> Planned,
        decimal TotalCapacityHours, decimal TotalRemainingWork, decimal TotalStoryPoints, IReadOnlyList<BacklogItemNode> Items);
    private sealed record SummaryNode(Guid Id, Guid BacklogLevelId, string Kind, string Name);
    private sealed record ColumnNode(Guid Id, string Name);
    private sealed record CardNode(Guid ItemId, string Title, Guid ColumnId, string Rank);
    private sealed record BoardNode(IReadOnlyList<ColumnNode> Columns, IReadOnlyList<CardNode> Cards);
    private sealed record CloseNode(int Moved);
}
