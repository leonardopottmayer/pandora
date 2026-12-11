using System.Net;
using System.Net.Http.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>
/// Covers the Projects J5 item organisation end to end: the area tree, releases, links between items and bulk edit.
/// </summary>
[Collection("Integration")]
public sealed class AreasReleasesLinksTests : IAsyncLifetime
{
    private const string Url = "/api/v1/projects";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AreasReleasesLinksTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_area_tree_tags_items_and_deleting_it_clears_them_with_history()
    {
        await AuthAsync("area1");
        var detail = await CreateProjectAsync("PAN");
        var story = detail.Types.Single(t => t.Name == "User Story");
        var backend = await SendAsync<AreaNode>(HttpMethod.Post, $"{Url}/PAN/areas", new { name = "Backend" });
        var identity = await SendAsync<AreaNode>(HttpMethod.Post, $"{Url}/PAN/areas", new { parentId = backend.Id, name = "Identity" });
        var front = await SendAsync<AreaNode>(HttpMethod.Post, $"{Url}/PAN/areas", new { name = "Front" });
        Assert.Equal("Backend › Identity", identity.Path);

        // Sibling names are unique ignoring case; nothing moves under itself; an unknown area is refused on items.
        Assert.Equal(HttpStatusCode.Conflict,
            (await _client.PostAsJsonAsync($"{Url}/PAN/areas", new { parentId = backend.Id, name = "identity" })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Url}/PAN/areas/{backend.Id}/move", new { parentId = identity.Id, position = 0 })).StatusCode);
        var refused = await _client.PostAsJsonAsync($"{Url}/PAN/items", new { itemTypeId = story.Id, title = "X", areaId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);

        // Rename, then Front first at the top.
        await SendAsync<AreaNode>(HttpMethod.Put, $"{Url}/PAN/areas/{identity.Id}", new { name = "Auth" });
        var tree = await SendAsync<IReadOnlyList<AreaNode>>(HttpMethod.Post, $"{Url}/PAN/areas/{front.Id}/move", new { position = 0 });
        Assert.Equal(["Front", "Backend"], tree.Select(a => a.Name));
        Assert.Equal("Backend › Auth", tree[1].Children.Single().Path);

        var item = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items", new { itemTypeId = story.Id, title = "Login", areaId = identity.Id });
        Assert.Equal(identity.Id, item.AreaId);
        var history = await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{item.Key}/history");
        Assert.Contains(history.Single().Changes, c => c is { Field: "area", Old: null, New: "Backend › Auth" });

        // Deleting Backend takes Auth with it and leaves the item without an area, with history.
        Assert.True((await _client.DeleteAsync($"{Url}/PAN/areas/{backend.Id}")).IsSuccessStatusCode);
        tree = await GetAsync<IReadOnlyList<AreaNode>>($"{Url}/PAN/areas");
        Assert.Equal(["Front"], tree.Select(a => a.Name));
        Assert.Equal(0, tree.Single().Position);
        var after = await GetItemAsync(item.Key);
        Assert.Null(after.AreaId);
        Assert.Equal(item.Version + 1, after.Version);
        history = await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{item.Key}/history");
        Assert.Contains(history, r => r.Changes.Any(c => c is { Field: "area", Old: "Backend › Auth", New: null }));
    }

    [Fact]
    public async Task Releases_are_named_once_per_project_and_deleting_one_clears_its_items()
    {
        await AuthAsync("release1");
        var detail = await CreateProjectAsync("PAN");
        var story = detail.Types.Single(t => t.Name == "User Story");
        var release = await SendAsync<ReleaseNode>(HttpMethod.Post, $"{Url}/PAN/releases",
            new { name = "1.0", targetDate = "2027-01-15", description = "First" });
        Assert.Equal("planned", release.State);

        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsJsonAsync($"{Url}/PAN/releases", new { name = " 1.0 " })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Url}/PAN/releases", new { name = "2.0", state = "shipped" })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Url}/PAN/releases", new { name = "2.0", description = new string('x', 2001) })).StatusCode);

        var updated = await SendAsync<ReleaseNode>(HttpMethod.Put, $"{Url}/PAN/releases/{release.Id}",
            new { name = "1.0", targetDate = "2027-01-20", state = "released" });
        Assert.Equal("released", updated.State);
        Assert.Null(updated.Description);

        // An item goes into the release through a plain update; the history shows its name.
        var item = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items", new { itemTypeId = story.Id, title = "Ship it" });
        item = await SendAsync<ItemNode>(HttpMethod.Put, $"{Url}/items/{item.Key}", new
        {
            version = item.Version, itemTypeId = item.ItemTypeId, stateId = item.StateId, title = "Ship it", tags = Array.Empty<string>(),
            releaseId = release.Id,
        });
        Assert.Equal(release.Id, item.ReleaseId);
        Assert.Contains(await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{item.Key}/history"),
            r => r.Changes.Any(c => c is { Field: "release", Old: null, New: "1.0" }));

        Assert.True((await _client.DeleteAsync($"{Url}/PAN/releases/{release.Id}")).IsSuccessStatusCode);
        Assert.Empty(await GetAsync<IReadOnlyList<ReleaseNode>>($"{Url}/PAN/releases"));
        var after = await GetItemAsync(item.Key);
        Assert.Null(after.ReleaseId);
        Assert.Equal(item.Version + 1, after.Version);
        Assert.Contains(await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{item.Key}/history"),
            r => r.Changes.Any(c => c is { Field: "release", Old: "1.0", New: null }));
    }

    [Fact]
    public async Task Links_read_both_ways_keep_related_once_record_history_and_go_with_their_items()
    {
        await AuthAsync("link1");
        var detail = await CreateProjectAsync("PAN");
        var story = detail.Types.Single(t => t.Name == "User Story");
        var a = await CreateItemAsync(story.Id, "A");
        var b = await CreateItemAsync(story.Id, "B");
        var c = await CreateItemAsync(story.Id, "C");

        var links = await SendAsync<IReadOnlyList<LinkNode>>(HttpMethod.Post, $"{Url}/items/{a.Key}/links", new { kind = "blocks", targetKey = b.Key });
        Assert.Equal(("blocks", "outgoing", "blocks", b.Key), Describe(links.Single()));
        var fromB = await GetAsync<IReadOnlyList<LinkNode>>($"{Url}/items/{b.Key}/links");
        Assert.Equal(("blocks", "incoming", "blocked by", a.Key), Describe(fromB.Single()));

        // An inverse kind stores the link the other way: C is blocked by A means A blocks C.
        await SendAsync<IReadOnlyList<LinkNode>>(HttpMethod.Post, $"{Url}/items/{c.Key}/links", new { kind = "blocked-by", targetKey = a.Key });
        Assert.Equal(2, (await GetAsync<IReadOnlyList<LinkNode>>($"{Url}/items/{a.Key}/links")).Count(l => l.Label == "blocks"));

        // related is stored once, whichever side adds it.
        await SendAsync<IReadOnlyList<LinkNode>>(HttpMethod.Post, $"{Url}/items/{b.Key}/links", new { kind = "related", targetKey = a.Key });
        Assert.Equal(HttpStatusCode.Conflict, (await PostLinkAsync(a.Key, "related", b.Key)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PostLinkAsync(a.Key, "blocks", b.Key)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostLinkAsync(a.Key, "related", a.Key)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostLinkAsync(a.Key, "parent", b.Key)).StatusCode);
        var other = await CreateProjectAsync("OTH");
        var foreign = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/OTH/items",
            new { itemTypeId = other.Types.Single(t => t.Name == "User Story").Id, title = "Elsewhere" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostLinkAsync(a.Key, "related", foreign.Key)).StatusCode);

        // Adding writes history on the item it was added from, no new version.
        var history = await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{a.Key}/history");
        Assert.Contains(history, r => r.Changes.Any(ch => ch is { Field: "link", Old: null } && ch.New == $"blocks {b.Key}"));
        Assert.Equal(a.Version, (await GetItemAsync(a.Key)).Version);

        // B removes its "blocked by A" by the stored kind; the history reads from B.
        Assert.True((await _client.DeleteAsync($"{Url}/items/{b.Key}/links?kind=blocks&targetKey={a.Key}")).IsSuccessStatusCode);
        Assert.Equal(["related"], (await GetAsync<IReadOnlyList<LinkNode>>($"{Url}/items/{b.Key}/links")).Select(l => l.Label));
        history = await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{b.Key}/history");
        Assert.Contains(history, r => r.Changes.Any(ch => ch is { Field: "link", New: null } && ch.Old == $"blocked by {a.Key}"));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Url}/items/{b.Key}/links?kind=blocks&targetKey={a.Key}")).StatusCode);

        // Deleting C drops its link from A.
        Assert.True((await _client.DeleteAsync($"{Url}/items/{c.Key}")).IsSuccessStatusCode);
        Assert.Equal([("related", b.Key)], (await GetAsync<IReadOnlyList<LinkNode>>($"{Url}/items/{a.Key}/links")).Select(l => (l.Label, l.Item.Key)));
    }

    [Fact]
    public async Task Bulk_edit_checks_every_item_first_then_changes_each_once()
    {
        await AuthAsync("bulk1");
        var me = (await GetAsync<MeNode>("/api/v1/identity/me")).Id;
        var detail = await CreateProjectAsync("PAN");
        var bug = detail.Types.Single(t => t.Name == "Bug");
        var story = detail.Types.Single(t => t.Name == "User Story");
        Guid State(string name) => bug.States.Single(s => s.Name == name).Id;
        await SendAsync<object>(HttpMethod.Put, $"{Url}/PAN/process/types/{bug.Id}/transitions", new[]
        {
            new { fromStateId = State("New"), toStateId = State("Active"), reasons = Array.Empty<string>() },
            new { fromStateId = State("Active"), toStateId = State("Resolved"), reasons = Array.Empty<string>() },
        });
        var sprint1 = await SendAsync<IdNode>(HttpMethod.Post, $"{Url}/PAN/iterations", new { name = "Sprint 1", startDate = "2026-12-07", endDate = "2026-12-18" });
        var sprint2 = await SendAsync<IdNode>(HttpMethod.Post, $"{Url}/PAN/iterations", new { name = "Sprint 2", startDate = "2026-12-21", endDate = "2027-01-01" });
        var b1 = await CreateItemAsync(bug.Id, "B1", sprint1.Id, ["ui"]);
        var b2 = await CreateItemAsync(bug.Id, "B2", sprint1.Id, ["ui", "login"]);
        var b3 = await CreateItemAsync(bug.Id, "B3", sprint1.Id);
        var s1 = await CreateItemAsync(story.Id, "S1", sprint1.Id);

        // Activate B1 and B2, move them to the next sprint, retag them, assign them to me.
        var changes = new
        {
            stateId = State("Active"), iterationId = sprint2.Id, assigneeId = me, addTags = new[] { "triaged" }, removeTags = new[] { "UI" },
        };
        Assert.Equal(2, (await BulkAsync([b1.Key, b2.Key], changes)).Updated);
        var b2After = await GetItemAsync(b2.Key);
        Assert.Equal((State("Active"), sprint2.Id, me, b2.Version + 1), (b2After.StateId, b2After.IterationId, b2After.AssigneeId, b2After.Version));
        Assert.Equal(["login", "triaged"], b2After.Tags);
        var revision = (await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{b2.Key}/history"))[0];
        Assert.Equal(["iteration", "state", "assignee", "tags"], revision.Changes.Select(c => c.Field));
        Assert.Contains(revision.Changes, c => c is { Field: "iteration", Old: "Sprint 1", New: "Sprint 2" });

        // The same edit again changes nothing: both skipped, no version, no history.
        Assert.Equal(0, (await BulkAsync([b1.Key, b2.Key], changes)).Updated);
        Assert.Equal(b2After.Version, (await GetItemAsync(b2.Key)).Version);

        // All or nothing: B3 is New, which may not go straight to Resolved, so B2 stays Active too.
        var failed = await PostBulkAsync([b2.Key, b3.Key], new { stateId = State("Resolved") });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, failed.StatusCode);
        var body = await failed.Content.ReadAsStringAsync();
        Assert.Contains("Items.BulkFailed", body);
        Assert.Contains(b3.Key, body);
        Assert.Equal((State("Active"), b2After.Version), ((await GetItemAsync(b2.Key)).StateId, (await GetItemAsync(b2.Key)).Version));

        // A Bug state does not fit the story; an unknown key and a field that cannot be cleared are refused.
        Assert.Contains(s1.Key, await (await PostBulkAsync([b1.Key, s1.Key], new { stateId = State("Active") })).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostBulkAsync(["PAN-999"], new { priority = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Url}/PAN/items/bulk", new { itemKeys = new[] { b1.Key }, changes = new { }, clear = new[] { "title" } })).StatusCode);

        // Clearing: the story and B3 go back to the backlog, with priority 2 set on the way.
        var cleared = await ReadAsync<BulkNode>(await _client.PostAsJsonAsync($"{Url}/PAN/items/bulk",
            new { itemKeys = new[] { s1.Key, b3.Key }, changes = new { priority = 2 }, clear = new[] { "iteration" } }));
        Assert.Equal(2, cleared.Updated);
        var s1After = await GetItemAsync(s1.Key);
        Assert.Null(s1After.IterationId);
        Assert.Equal((short)2, s1After.Priority);
    }

    private static (string, string, string, string) Describe(LinkNode l) => (l.Kind, l.Direction, l.Label, l.Item.Key);

    private Task<HttpResponseMessage> PostLinkAsync(string key, string kind, string targetKey) =>
        _client.PostAsJsonAsync($"{Url}/items/{key}/links", new { kind, targetKey });

    private Task<HttpResponseMessage> PostBulkAsync(string[] keys, object changes) =>
        _client.PostAsJsonAsync($"{Url}/PAN/items/bulk", new { itemKeys = keys, changes });

    private async Task<BulkNode> BulkAsync(string[] keys, object changes) => await ReadAsync<BulkNode>(await PostBulkAsync(keys, changes));

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<DetailNode> CreateProjectAsync(string key)
    {
        var response = await _client.PostAsJsonAsync(Url, new { key, name = "Pandora", template = "agile" });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await GetAsync<DetailNode>($"{Url}/{key}");
    }

    private Task<ItemNode> CreateItemAsync(Guid typeId, string title, Guid? iterationId = null, string[]? tags = null) =>
        SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items", new { itemTypeId = typeId, title, iterationId, tags });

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
    private sealed record IdNode(Guid Id);
    private sealed record StateNode(Guid Id, string Name);
    private sealed record TypeNode(Guid Id, string Name, IReadOnlyList<StateNode> States);
    private sealed record DetailNode(IReadOnlyList<TypeNode> Types);
    private sealed record ItemNode(
        Guid Id, string Key, Guid ItemTypeId, Guid StateId, int Version, Guid? IterationId, Guid? AreaId, Guid? ReleaseId, Guid? AssigneeId,
        short? Priority, IReadOnlyList<string> Tags);
    private sealed record ChangeNode(string Field, string? Old, string? New);
    private sealed record RevisionNode(IReadOnlyList<ChangeNode> Changes);
    private sealed record AreaNode(Guid Id, Guid? ParentId, string Name, int Position, string Path, IReadOnlyList<AreaNode> Children);
    private sealed record ReleaseNode(Guid Id, string Name, DateOnly? TargetDate, string State, string? Description);
    private sealed record LinkedNode(Guid Id, string Key, string Title);
    private sealed record LinkNode(string Kind, string Direction, string Label, LinkedNode Item);
    private sealed record BulkNode(int Updated);
}
