using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Study;

/// <summary>The topic tree and trails (E5) with a fake Assistant: parents, suggestions and the starter page in Notes.</summary>
[Collection("Integration")]
public sealed class StudyTrailTests : IAsyncLifetime
{
    private const string Url = "/api/v1/study";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;
    private readonly FakeCompletion _ai = new();

    public StudyTrailTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<ITextCompletion>(_ai)));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public async Task DisposeAsync() { _client.Dispose(); await _host.DisposeAsync(); }

    [Fact]
    public async Task Topics_form_a_tree_without_cycles_and_deleting_a_parent_lifts_its_children()
    {
        await AuthAsync("trail1");
        var networks = await PostAsync<TopicNode>($"{Url}/topics", new { name = "Networks" });
        var tcp = await PostAsync<TopicNode>($"{Url}/topics", new { name = "TCP", parentId = networks.Id });
        Assert.Equal(networks.Id, tcp.ParentId);

        var cycle = await _client.PutAsJsonAsync($"{Url}/topics/{networks.Id}",
            new { name = "Networks", newCardsPerDay = 10, reviewsPerDay = 100, schedulerKey = "fsrs", parentId = tcp.Id });
        Assert.Equal(HttpStatusCode.BadRequest, cycle.StatusCode);
        var unknown = await _client.PostAsJsonAsync($"{Url}/topics", new { name = "X", parentId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);

        Assert.True((await _client.DeleteAsync($"{Url}/topics/{networks.Id}")).IsSuccessStatusCode);
        Assert.Null(Assert.Single(await GetAsync<List<TopicNode>>($"{Url}/topics")).ParentId);
    }

    [Fact]
    public async Task Suggestions_come_from_the_tree_and_a_starter_page_becomes_a_source()
    {
        await AuthAsync("trail2");
        var networks = await PostAsync<TopicNode>($"{Url}/topics", new { name = "Networks" });
        await PostAsync<TopicNode>($"{Url}/topics", new { name = "TCP", parentId = networks.Id });

        _ai.Reply = Result<string>.Success("""{"topics": [{"name": "UDP", "description": "Datagrams", "reason": "Pairs with TCP."}, {"name": "tcp"}]}""");
        var suggested = await PostAsync<List<SuggestionNode>>($"{Url}/topics/suggestions", new { parentId = networks.Id });
        Assert.Equal("UDP", Assert.Single(suggested).Name);
        Assert.Contains("\"focus\":{\"Name\":\"Networks\"", _ai.LastText);
        Assert.Contains("\"parent\":\"Networks\"", _ai.LastText);
        _ai.Reply = Result<string>.Success("Sure! UDP is a good next step.");
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync($"{Url}/topics/suggestions", new { })).StatusCode);

        var udp = await PostAsync<TopicNode>($"{Url}/topics", new { name = "UDP", description = "Datagrams", parentId = networks.Id });
        var folder = await PostAsync<IdNode>("/api/v1/notes/folders", new { name = "Studies" });
        _ai.Reply = Result<string>.Success("UDP sends datagrams.\n\n## Ports\n\n- 53 for DNS");
        var source = await PostAsync<SourceNode>($"{Url}/topics/{udp.Id}/starter-page", new { folderId = folder.Id });
        Assert.Equal(("page", true, "UDP"), (source.Kind, source.Available, source.Name));
        Assert.Contains("\"path\":[\"Networks\"]", _ai.LastText);

        var page = await GetAsync<PageDoc>($"/api/v1/notes/pages/{source.NotesId}");
        Assert.Equal(folder.Id, page.FolderId);
        Assert.Contains("\"heading\"", page.Content.GetRawText());
        Assert.Single(await GetAsync<List<SourceNode>>($"{Url}/topics/{udp.Id}/sources"));

        // A failing Assistant creates no page.
        _ai.Reply = Result<string>.Failure([Error.Validation("Assistant.NotEnabled", "No assistant.")]);
        Assert.False((await _client.PostAsJsonAsync($"{Url}/topics/{udp.Id}/starter-page", new { })).IsSuccessStatusCode);
        Assert.Single(await GetAsync<List<SourceNode>>($"{Url}/topics/{udp.Id}/sources"));
    }

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record TopicNode(Guid Id, string Name, Guid? ParentId);
    private sealed record SuggestionNode(string Name, string? Description, string Reason);
    private sealed record SourceNode(string Kind, Guid NotesId, bool Available, string? Name);
    private sealed record PageDoc(Guid? FolderId, System.Text.Json.JsonElement Content);

    private sealed class FakeCompletion : ITextCompletion
    {
        public Result<string> Reply { get; set; } = Result<string>.Success("{}");
        public string LastText { get; private set; } = string.Empty;

        public Task<Result<string>> CompleteAsync(Guid userId, string instruction, string text, CancellationToken ct = default)
        {
            LastText = text;
            return Task.FromResult(Reply);
        }
    }
}
