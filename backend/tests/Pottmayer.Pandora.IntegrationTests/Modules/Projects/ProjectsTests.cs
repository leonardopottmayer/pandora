using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>
/// Covers the Projects J1 endpoints end to end: a project from a template, the item tree and its parent rules,
/// optimistic concurrency, history, comments, attachments, and that a non-member sees nothing.
/// </summary>
[Collection("Integration")]
public sealed class ProjectsTests : IAsyncLifetime
{
    private const string Url = "/api/v1/projects";
    private const string Doc = """{"version":1,"blocks":[{"id":"a1","type":"paragraph","content":[{"text":"Hello"}]}]}""";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ProjectsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Agile_project_builds_an_epic_feature_story_task_tree()
    {
        await AuthAsync("prj1");
        var detail = await CreateProjectAsync("PAN");
        Assert.Equal("admin", detail.Project.Role);
        Assert.Equal(["Epic", "Feature", "User Story", "Bug", "Task"], detail.Types.Select(t => t.Name));

        var epic = await CreateItemAsync("PAN", Type(detail, "Epic"), "Platform");
        var feature = await CreateItemAsync("PAN", Type(detail, "Feature"), "Sign in", epic.Id);
        var story = await CreateItemAsync("PAN", Type(detail, "User Story"), "Email login", feature.Id);
        var task = await CreateItemAsync("PAN", Type(detail, "Task"), "Form", story.Id);

        Assert.Equal(["PAN-1", "PAN-2", "PAN-3", "PAN-4"], new[] { epic.Key, feature.Key, story.Key, task.Key });
        Assert.Equal("PAN-3", task.ParentKey);

        var children = (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<SummaryNode>>>($"{Url}/PAN/items?parentId={story.Id}"))!.Data;
        Assert.Equal("Form", Assert.Single(children).Title);

        // A story under an epic skips a level; an item cannot become its own grandchild; a parent with children stays.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await PostItemAsync("PAN", Type(detail, "User Story"), "Bad", epic.Id)).StatusCode);
        var epicNow = await GetItemAsync(epic.Key);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await PutItemAsync(epicNow, epicNow.StateId, "Platform", parentId: task.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"{Url}/items/{story.Key}")).StatusCode);
        Assert.True((await _client.DeleteAsync($"{Url}/items/{task.Key}")).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/items/{task.Key}")).StatusCode);

        // The whole tree, its process and its types go with the project.
        Assert.True((await _client.DeleteAsync($"{Url}/PAN")).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/items/{story.Key}")).StatusCode);
    }

    [Fact]
    public async Task Duplicate_or_bad_keys_are_refused()
    {
        await AuthAsync("prj2");
        await CreateProjectAsync("PAN");

        Assert.Equal(HttpStatusCode.Conflict,
            (await _client.PostAsJsonAsync(Url, new { key = "PAN", name = "Again", template = "basic" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync(Url, new { key = "p", name = "Bad", template = "basic" })).StatusCode);
    }

    [Fact]
    public async Task A_new_key_keeps_the_old_one_working_and_reserved()
    {
        await AuthAsync("prj-key");
        var detail = await CreateProjectAsync("PAN");
        var epic = await CreateItemAsync("PAN", Type(detail, "Epic"), "Platform");
        await CreateProjectAsync("QQQ");

        // Another project's key is taken; a bad one is refused; neither changes the name.
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PutAsJsonAsync($"{Url}/PAN", new { name = "Renamed", key = "QQQ" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync($"{Url}/PAN", new { name = "Renamed", key = "1" })).StatusCode);

        var renamed = await _client.PutAsJsonAsync($"{Url}/PAN", new { name = "Pandora", key = "pdr" });
        Assert.True(renamed.IsSuccessStatusCode);
        var project = (await renamed.Content.ReadFromJsonAsync<Envelope<KeyedProjectNode>>())!.Data;
        Assert.Equal(("PDR", "Pandora"), (project.Key, project.Name));
        Assert.Equal(["PAN"], project.PreviousKeys);

        // The old key still opens the project and its items, which answer with the new key.
        var byOld = (await _client.GetFromJsonAsync<Envelope<DetailNode>>($"{Url}/PAN"))!.Data;
        Assert.Equal("PDR", byOld.Project.Key);
        Assert.Equal("PDR-1", (await GetItemAsync("PAN-1")).Key);
        var query = await _client.PostAsJsonAsync($"{Url}/PDR/query", new { text = $"key = {epic.Key}" });
        Assert.Contains("\"PDR-1\"", await query.Content.ReadAsStringAsync());

        // The old key stays reserved, for new projects and renames alike.
        Assert.Equal(HttpStatusCode.Conflict,
            (await _client.PostAsJsonAsync(Url, new { key = "PAN", name = "Again", template = "basic" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PutAsJsonAsync($"{Url}/QQQ", new { name = "Q", key = "PAN" })).StatusCode);

        // The project itself can go back to it.
        var back = await _client.PutAsJsonAsync($"{Url}/PDR", new { name = "Pandora", key = "PAN" });
        var restored = (await back.Content.ReadFromJsonAsync<Envelope<KeyedProjectNode>>())!.Data;
        Assert.Equal("PAN", restored.Key);
        Assert.Equal(["PDR"], restored.PreviousKeys);
    }

    [Fact]
    public async Task An_edit_records_history_and_a_stale_version_conflicts()
    {
        await AuthAsync("prj3");
        var detail = await CreateProjectAsync("PAN");
        var story = await CreateItemAsync("PAN", Type(detail, "User Story"), "Login");
        var active = detail.Types.Single(t => t.Name == "User Story").States.Single(s => s.Name == "Active");

        var saved = await PutItemAsync(story, active.Id, "Login v2");
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PutItemAsync(story, active.Id, "Login v3")).StatusCode);

        var after = await GetItemAsync(story.Key);
        Assert.Equal(2, after.Version);
        Assert.Equal("Hello", after.DescriptionText);

        var history = (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<RevisionNode>>>($"{Url}/items/{story.Key}/history"))!.Data;
        Assert.Equal(2, history.Count);
        Assert.Contains(history, r => r.Changes.Any(c => c is { Field: "state", Old: "New", New: "Active" }));
    }

    [Fact]
    public async Task Comments_and_attachments_round_trip()
    {
        await AuthAsync("prj4");
        var detail = await CreateProjectAsync("PAN");
        var bug = await CreateItemAsync("PAN", Type(detail, "Bug"), "Crash");
        var itemUrl = $"{Url}/items/{bug.Key}";

        var comment = await _client.PostAsJsonAsync($"{itemUrl}/comments", new { body = Doc });
        Assert.Equal(HttpStatusCode.OK, comment.StatusCode);
        var commentId = (await comment.Content.ReadFromJsonAsync<Envelope<CommentNode>>())!.Data.Id;
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"{itemUrl}/comments/{commentId}", new { body = Doc })).StatusCode);

        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent("log line"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(file, "file", "crash.log");
        var upload = await _client.PostAsync($"{itemUrl}/attachments", form);
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var attachment = (await upload.Content.ReadFromJsonAsync<Envelope<AttachmentNode>>())!.Data;
        Assert.Equal("log line", await _client.GetStringAsync($"{itemUrl}/attachments/{attachment.Id}"));

        // The file is in the library's Projects folder; the item shows it, so the library will not delete it.
        var libraryFile = $"/api/v1/files/library/{attachment.LibraryFileId}";
        var usage = Assert.Single((await _client.GetFromJsonAsync<Envelope<LibraryDetailNode>>(libraryFile))!.Data.Usages);
        Assert.Equal(("projects", $"{bug.Key} Crash", $"/projects/PAN/items/{bug.Key}"), (usage.Module, usage.Label, usage.Url));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync(libraryFile)).StatusCode);

        // The same library file attached again, without a copy.
        var again = await _client.PostAsJsonAsync($"{itemUrl}/attachments/from-library", new { libraryFileId = attachment.LibraryFileId });
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var second = (await again.Content.ReadFromJsonAsync<Envelope<AttachmentNode>>())!.Data;
        Assert.Equal(("crash.log", attachment.LibraryFileId), (second.FileName, second.LibraryFileId));

        Assert.True((await _client.DeleteAsync($"{itemUrl}/comments/{commentId}")).IsSuccessStatusCode);
        Assert.True((await _client.DeleteAsync($"{itemUrl}/attachments/{attachment.Id}")).IsSuccessStatusCode);
        Assert.True((await _client.DeleteAsync($"{itemUrl}/attachments/{second.Id}")).IsSuccessStatusCode);
        Assert.Empty((await _client.GetFromJsonAsync<Envelope<IReadOnlyList<AttachmentNode>>>($"{itemUrl}/attachments"))!.Data);
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync(libraryFile)).StatusCode);
        var comments = (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<CommentNode>>>($"{itemUrl}/comments"))!.Data;
        Assert.All(comments, c => Assert.NotNull(c.DeletedAt));
    }

    [Fact]
    public async Task A_non_member_finds_nothing()
    {
        await AuthAsync("prj-owner");
        var detail = await CreateProjectAsync("PAN");
        var item = await CreateItemAsync("PAN", Type(detail, "Epic"), "Secret");

        await AuthAsync("prj-intruder");
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/PAN")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/items/{item.Key}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Url}/PAN")).StatusCode);
        Assert.Empty((await _client.GetFromJsonAsync<Envelope<IReadOnlyList<ProjectNode>>>(Url))!.Data);
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private static Guid Type(DetailNode detail, string name) => detail.Types.Single(t => t.Name == name).Id;

    private async Task<DetailNode> CreateProjectAsync(string key)
    {
        var response = await _client.PostAsJsonAsync(Url, new { key, name = "Pandora", template = "agile" });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await _client.GetFromJsonAsync<Envelope<DetailNode>>($"{Url}/{key}"))!.Data;
    }

    private Task<HttpResponseMessage> PostItemAsync(string projectKey, Guid typeId, string title, Guid? parentId = null) =>
        _client.PostAsJsonAsync($"{Url}/{projectKey}/items", new { itemTypeId = typeId, parentId, title, description = Doc });

    private async Task<ItemNode> CreateItemAsync(string projectKey, Guid typeId, string title, Guid? parentId = null)
    {
        var response = await PostItemAsync(projectKey, typeId, title, parentId);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<Envelope<ItemNode>>())!.Data;
    }

    private async Task<ItemNode> GetItemAsync(string key) =>
        (await _client.GetFromJsonAsync<Envelope<ItemNode>>($"{Url}/items/{key}"))!.Data;

    private Task<HttpResponseMessage> PutItemAsync(ItemNode item, Guid stateId, string title, Guid? parentId = null) =>
        _client.PutAsJsonAsync($"{Url}/items/{item.Key}", new
        {
            version = item.Version, itemTypeId = item.ItemTypeId, parentId = parentId ?? item.ParentId, stateId, title,
            description = item.Description, tags = Array.Empty<string>(),
        });

    private sealed record Envelope<T>(T Data);
    private sealed record ProjectNode(string Key, string Role);
    private sealed record KeyedProjectNode(string Key, string Name, IReadOnlyList<string> PreviousKeys);
    private sealed record DetailNode(ProjectNode Project, IReadOnlyList<TypeNode> Types);
    private sealed record TypeNode(Guid Id, string Name, IReadOnlyList<StateNode> States);
    private sealed record StateNode(Guid Id, string Name);
    private sealed record ItemNode(Guid Id, string Key, Guid ItemTypeId, Guid? ParentId, string? ParentKey, string? Description,
        string DescriptionText, Guid StateId, int Version);
    private sealed record SummaryNode(Guid Id, string Title);
    private sealed record ChangeNode(string Field, string? Old, string? New);
    private sealed record RevisionNode(IReadOnlyList<ChangeNode> Changes);
    private sealed record CommentNode(Guid Id, DateTimeOffset? DeletedAt);
    private sealed record AttachmentNode(Guid Id, string FileName, Guid LibraryFileId);
    private sealed record UsageNode(string Module, string Label, string Url);
    private sealed record LibraryDetailNode(IReadOnlyList<UsageNode> Usages);
}
