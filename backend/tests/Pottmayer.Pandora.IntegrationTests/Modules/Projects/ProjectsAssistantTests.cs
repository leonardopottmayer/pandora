using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>J7: the Assistant creates, lists, changes and comments on work items, resolving every name locally.</summary>
[Collection("Integration")]
public sealed class ProjectsAssistantTests : IAsyncLifetime
{
    private const string Url = "/api/v1/projects";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ProjectsAssistantTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_assistant_creates_lists_changes_and_comments_on_items()
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "prj-assist@example.com", "prj-assist");
        var created = await _client.PostAsJsonAsync(Url, new { key = "ASS", name = "Assistente", template = "agile" });
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());

        using var scope = _factory.Services.CreateScope();
        var tools = scope.ServiceProvider.GetServices<IAssistantTool>().ToDictionary(t => t.Descriptor.Name);

        // The user id comes from the first item, made through the API.
        var seed = await _client.GetFromJsonAsync<JsonElement>($"{Url}/ASS");
        var storyType = seed.GetProperty("data").GetProperty("types").EnumerateArray()
            .First(t => t.GetProperty("name").GetString() == "User Story").GetProperty("id").GetGuid();
        var first = await _client.PostAsJsonAsync($"{Url}/ASS/items", new { itemTypeId = storyType, title = "Checkout flow" });
        var userId = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("createdBy").GetGuid();
        var context = new AssistantToolContext(userId, "pt-BR", TimeZoneInfo.Utc);

        // Create: the only project needs no name; a type by name; a project by name.
        var bug = await tools["create_work_item"].ExecuteAsync(context, Json("""{ "title": "Login falha com MFA", "type": "bug", "priority": 1 }"""));
        Assert.True(bug.Success, bug.Message);
        Assert.Contains("ASS-2", bug.Message);
        var plain = await tools["create_work_item"].ExecuteAsync(context, Json("""{ "title": "Revisar textos", "project": "assistente", "description": "Todos os botões" }"""));
        Assert.True(plain.Success, plain.Message);
        var missing = await tools["create_work_item"].ExecuteAsync(context, Json("""{ "title": "X", "project": "ZZZ" }"""));
        Assert.False(missing.Success);
        Assert.Contains("ZZZ", missing.Message);

        var item = await ItemAsync("ASS-2");
        Assert.Equal(1, item.GetProperty("priority").GetInt32());
        Assert.Contains("Todos os botões", (await ItemAsync("ASS-3")).GetProperty("descriptionText").GetString());

        // List: open items, numbered for refs, nothing in a sprint.
        var open = await tools["list_work_items"].ExecuteAsync(context, Json("{}"));
        Assert.True(open.Success, open.Message);
        Assert.Equal(3, open.Listed!.Count);
        Assert.Contains("ASS-2 Login falha com MFA", open.Message);
        Assert.DoesNotContain("Login", open.Recap);
        var sprint = await tools["list_work_items"].ExecuteAsync(context, Json("""{ "scope": "sprint" }"""));
        Assert.Null(sprint.Listed);

        // Update: a category word closes the item; a title word finds it; a missing state says which exist.
        var close = await tools["update_work_item"].ExecuteAsync(context, Json("""{ "item": "ass-2", "state": "done" }"""));
        Assert.True(close.Success, close.Message);
        Assert.Contains("ASS-2 agora está em", close.Message);
        var bugStates = seed.GetProperty("data").GetProperty("types").EnumerateArray()
            .First(t => t.GetProperty("name").GetString() == "Bug").GetProperty("states").EnumerateArray();
        var closedState = (await ItemAsync("ASS-2")).GetProperty("stateId").GetGuid();
        Assert.Equal("completed", bugStates.First(s => s.GetProperty("id").GetGuid() == closedState).GetProperty("category").GetString());

        var renamed = await tools["update_work_item"].ExecuteAsync(context, Json("""{ "item": "checkout", "title": "Checkout em uma página" }"""));
        Assert.True(renamed.Success, renamed.Message);
        Assert.Equal("Checkout em uma página", (await ItemAsync("ASS-1")).GetProperty("title").GetString());
        var unknown = await tools["update_work_item"].ExecuteAsync(context, Json("""{ "item": "ASS-1", "state": "Voando" }"""));
        Assert.False(unknown.Success);

        // A target found before a confirmation is pinned and leads back to the item.
        var target = await ((IAssistantTargetedTool)tools["comment_work_item"]).FindTargetAsync(context, Json("""{ "item": "revisar", "text": "x" }"""));
        Assert.Equal("ASS-3 Revisar textos", target.Target!.Label);
        var pinned = ListedRefs.PinTarget(Json("""{ "item": "revisar", "text": "Feito na revisão" }"""), target.Target);
        var comment = await tools["comment_work_item"].ExecuteAsync(context, pinned);
        Assert.True(comment.Success, comment.Message);
        var comments = await _client.GetFromJsonAsync<JsonElement>($"{Url}/items/ASS-3/comments");
        Assert.Single(comments.GetProperty("data").EnumerateArray());

        // Done items leave the open list and show under done.
        Assert.Equal(2, (await tools["list_work_items"].ExecuteAsync(context, Json("{}"))).Listed!.Count);
        Assert.Single((await tools["list_work_items"].ExecuteAsync(context, Json("""{ "scope": "done" }"""))).Listed!);
    }

    private async Task<JsonElement> ItemAsync(string key) =>
        (await _client.GetFromJsonAsync<JsonElement>($"{Url}/items/{key}")).GetProperty("data");

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
