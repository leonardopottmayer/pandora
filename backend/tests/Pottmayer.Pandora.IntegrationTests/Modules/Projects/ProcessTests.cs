using System.Net;
using System.Net.Http.Json;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>
/// Covers the Projects J2 process editor end to end: a custom type with its own workflow and reasons, removing a
/// state with items in it, types and levels in use, and that only a project admin edits the process.
/// </summary>
[Collection("Integration")]
public sealed class ProcessTests : IAsyncLifetime
{
    private const string Url = "/api/v1/projects";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ProcessTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_spike_type_follows_its_own_workflow_with_reasons()
    {
        await AuthAsync("proc1");
        var detail = await CreateProjectAsync("PAN");
        var stories = detail.Levels.Single(l => l.Kind == "requirement");

        var spike = await SendAsync<TypeNode>(HttpMethod.Post, $"{Url}/PAN/process/types", new
        {
            backlogLevelId = stories.Id, name = "Spike", icon = "experiment", color = "#722ed1",
            allowedParentTypeIds = new[] { detail.Types.Single(t => t.Name == "Feature").Id }, hiddenSystemFields = new[] { "storyPoints" },
        });
        Assert.Equal(["New", "Active", "Resolved", "Closed"], spike.States.Select(s => s.Name));
        Assert.Equal("#722ED1", spike.Color);
        Assert.Empty(spike.Transitions);

        // Its own states: Research instead of Active, and a Closed that takes a reason.
        spike = await SendAsync<TypeNode>(HttpMethod.Post, $"{Url}/PAN/process/types/{spike.Id}/states",
            new { name = "Research", color = "#1677FF", category = "in-progress" });
        Guid Id(string name) => spike.States.Single(s => s.Name == name).Id;
        spike = await SendAsync<TypeNode>(HttpMethod.Put, $"{Url}/PAN/process/types/{spike.Id}/transitions", new[]
        {
            new { fromStateId = Id("New"), toStateId = Id("Research"), reasons = Array.Empty<string>() },
            new { fromStateId = Id("Research"), toStateId = Id("Closed"), reasons = new[] { "Answered", "Abandoned" } },
        });
        Assert.Equal(2, spike.Transitions.Count);

        // Two custom fields on the type: a required timebox with a default, and an optional outcome.
        var timebox = await SendAsync<FieldNode>(HttpMethod.Post, $"{Url}/PAN/process/fields",
            new { name = "Timebox hours", type = "number", config = new { min = 1, max = 40 } });
        var outcome = await SendAsync<FieldNode>(HttpMethod.Post, $"{Url}/PAN/process/fields", new
        {
            name = "Outcome", type = "single-select",
            config = new { options = new[] { new { id = "go", label = "Go" }, new { id = "no-go", label = "No go" } } },
        });
        await SendAsync<IReadOnlyList<object>>(HttpMethod.Put, $"{Url}/PAN/process/types/{spike.Id}/fields", new object[]
        {
            new { fieldId = timebox.Id, isRequired = true, defaultValue = 8 },
            new { fieldId = outcome.Id, isRequired = false, defaultValue = (object?)null },
        });

        var item = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items", new { itemTypeId = spike.Id, title = "Try Kafka" });
        Assert.Equal(Id("New"), item.StateId);
        Assert.Equal(8, item.Custom.GetProperty(timebox.Id.ToString()).GetInt32());

        // New → Closed is not a transition; Research → Closed is, with one of its reasons.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PutItemAsync(item, Id("Closed"), null)).StatusCode);
        item = await ReadAsync<ItemNode>(await PutItemAsync(item, Id("Research"), null));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PutItemAsync(item, Id("Closed"), "Bored")).StatusCode);
        var closing = await _client.PutAsJsonAsync($"{Url}/items/{item.Key}", new
        {
            version = item.Version, itemTypeId = item.ItemTypeId, parentId = item.ParentId, stateId = Id("Closed"), title = item.Title,
            tags = Array.Empty<string>(), reason = "Answered", custom = new Dictionary<Guid, object> { [outcome.Id] = "go" },
        });
        item = await ReadAsync<ItemNode>(closing);
        Assert.Equal("go", item.Custom.GetProperty(outcome.Id.ToString()).GetString());

        Assert.Equal("Answered", item.Reason);
        var history = await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{item.Key}/history");
        Assert.Contains(history, r => r.Changes.Any(c => c is { Field: "reason", New: "Answered" }));
        Assert.Contains(history, r => r.Changes.Any(c => c is { Field: "state", Old: "Research", New: "Closed" }));
        Assert.Contains(history, r => r.Changes.Any(c => c.Field == $"custom:{outcome.Id}" && c.New == "Go"));
    }

    [Fact]
    public async Task Removing_a_state_moves_its_items_with_history()
    {
        await AuthAsync("proc2");
        var detail = await CreateProjectAsync("PAN");
        var bug = detail.Types.Single(t => t.Name == "Bug");
        Guid Id(string name) => bug.States.Single(s => s.Name == name).Id;
        var item = await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items", new { itemTypeId = bug.Id, title = "Crash" });
        item = await ReadAsync<ItemNode>(await PutItemAsync(item, Id("Resolved"), null));
        var typeUrl = $"{Url}/PAN/process/types/{bug.Id}";

        // Resolved is the only state of its category, and it has an item.
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"{typeUrl}/states/{Id("Resolved")}?moveTo={Id("Active")}")).StatusCode);
        var withFixed = await SendAsync<TypeNode>(HttpMethod.Post, $"{typeUrl}/states", new { name = "Fixed", color = "#13C2C2", category = "resolved" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.DeleteAsync($"{typeUrl}/states/{Id("Resolved")}")).StatusCode);

        var after = await ReadAsync<TypeNode>(await _client.DeleteAsync($"{typeUrl}/states/{Id("Resolved")}?moveTo={withFixed.States.Single(s => s.Name == "Fixed").Id}"));

        Assert.DoesNotContain(after.States, s => s.Name == "Resolved");
        var moved = await GetAsync<ItemNode>($"{Url}/items/{item.Key}");
        Assert.Equal(after.States.Single(s => s.Name == "Fixed").Id, moved.StateId);
        Assert.Equal(item.Version + 1, moved.Version);
        var history = await GetAsync<IReadOnlyList<RevisionNode>>($"{Url}/items/{item.Key}/history");
        Assert.Contains(history, r => r.Changes.Any(c => c is { Field: "state", Old: "Resolved", New: "Fixed" }));
    }

    [Fact]
    public async Task Types_and_levels_in_use_stay()
    {
        await AuthAsync("proc3");
        var detail = await CreateProjectAsync("PAN");
        var epic = detail.Types.Single(t => t.Name == "Epic");
        await SendAsync<ItemNode>(HttpMethod.Post, $"{Url}/PAN/items", new { itemTypeId = epic.Id, title = "Platform" });

        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"{Url}/PAN/process/types/{epic.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"{Url}/PAN/process/levels/{epic.BacklogLevelId}")).StatusCode);
        var task = detail.Levels.Single(l => l.Kind == "task");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.DeleteAsync($"{Url}/PAN/process/levels/{task.Id}")).StatusCode);

        // A new portfolio level lands right above the requirement level, and goes away while unused.
        var initiatives = await SendAsync<LevelNode>(HttpMethod.Post, $"{Url}/PAN/process/levels", new { name = "Initiatives" });
        var levels = (await GetAsync<DetailNode>($"{Url}/PAN")).Levels;
        Assert.Equal(["Epics", "Features", "Initiatives", "Stories", "Tasks"], levels.Select(l => l.Name));
        var reordered = await SendAsync<IReadOnlyList<LevelNode>>(HttpMethod.Put, $"{Url}/PAN/process/levels/order",
            new { ids = new[] { initiatives.Id, levels[0].Id, levels[1].Id } });
        Assert.Equal(["Initiatives", "Epics", "Features", "Stories", "Tasks"], reordered.Select(l => l.Name));
        Assert.True((await _client.DeleteAsync($"{Url}/PAN/process/levels/{initiatives.Id}")).IsSuccessStatusCode);

        // An unused type goes, and leaves the allowed parents of the types under it.
        var feature = detail.Types.Single(t => t.Name == "Feature");
        Assert.True((await _client.DeleteAsync($"{Url}/PAN/process/types/{feature.Id}")).IsSuccessStatusCode);
        var types = (await GetAsync<DetailNode>($"{Url}/PAN")).Types;
        Assert.DoesNotContain(types, t => t.Name == "Feature");
        Assert.All(types, t => Assert.DoesNotContain(feature.Id, t.AllowedParentTypeIds));
    }

    [Fact]
    public async Task Only_an_admin_edits_the_process()
    {
        await AuthAsync("proc-owner");
        var detail = await CreateProjectAsync("PAN");
        var url = $"{Url}/PAN/process/levels";

        await AuthAsync("proc-member");
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PostAsJsonAsync(url, new { name = "X" })).StatusCode);

        await AddMemberAsync(detail.Project.Id, "member");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.PostAsJsonAsync(url, new { name = "X" })).StatusCode);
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

    private Task<HttpResponseMessage> PutItemAsync(ItemNode item, Guid stateId, string? reason) =>
        _client.PutAsJsonAsync($"{Url}/items/{item.Key}", new
        {
            version = item.Version, itemTypeId = item.ItemTypeId, parentId = item.ParentId, stateId, title = item.Title,
            tags = Array.Empty<string>(), reason,
        });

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
    private sealed record DetailNode(ProjectNode Project, IReadOnlyList<LevelNode> Levels, IReadOnlyList<TypeNode> Types);
    private sealed record TransitionNode(Guid FromStateId, Guid ToStateId, IReadOnlyList<string> Reasons);
    private sealed record TypeNode(
        Guid Id, Guid BacklogLevelId, string Name, string Color, IReadOnlyList<Guid> AllowedParentTypeIds,
        IReadOnlyList<StateNode> States, IReadOnlyList<TransitionNode> Transitions);
    private sealed record StateNode(Guid Id, string Name);
    private sealed record ItemNode(
        Guid Id, string Key, Guid ItemTypeId, Guid? ParentId, string Title, Guid StateId, string? Reason, System.Text.Json.JsonElement Custom,
        int Version);
    private sealed record FieldNode(Guid Id, string Name);
    private sealed record ChangeNode(string Field, string? Old, string? New);
    private sealed record RevisionNode(IReadOnlyList<ChangeNode> Changes);
}
