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

/// <summary>
/// Card generation (spec §7) with a fake Assistant: drafts, dropping invalid and repeated cards, accepting and
/// discarding, a provider failure, and a source page showing as changed until it is generated or marked seen.
/// Also the ai grader (spec §4.3) and the card's source excerpt (§8.3), with the same fake.
/// </summary>
[Collection("Integration")]
public sealed class StudyGenerationTests : IAsyncLifetime
{
    private const string Url = "/api/v1/study";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;
    private readonly FakeCompletion _ai = new();

    public StudyGenerationTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<ITextCompletion>(_ai)));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public async Task DisposeAsync() { _client.Dispose(); await _host.DisposeAsync(); }

    private const string Reply = """
        ```json
        {"cards": [
          {"kind": "basic", "content": {"front": "What does a partition give Kafka?", "back": "Ordering and parallelism."}, "blocks": ["p1", "unknown"]},
          {"kind": "short-answer", "content": {"question": "Default port of Kafka?", "answer": "9092"}, "blocks": ["p2"]},
          {"kind": "multiple-choice", "content": {"question": "Pick one", "options": ["a"], "correct": [3]}, "blocks": []},
          {"kind": "explain", "content": {"prompt": "Explain consumer groups"}, "blocks": []},
          {"kind": "basic", "content": {"front": "  What is a TOPIC?! ", "back": "A named log."}, "blocks": ["p1"]}
        ]}
        ```
        """;

    [Fact]
    public async Task A_page_becomes_drafts_that_are_accepted_or_discarded()
    {
        await AuthAsync("gen1");
        var (topic, page) = await TopicWithPageAsync();
        await PostAsync<CardNode>($"{Url}/topics/{topic}/cards", new { kind = "basic", content = new { front = "What is a topic?", back = "A log." } });
        _ai.Reply = Result<string>.Success(Reply);

        var generated = await PostAsync<GeneratedNode>($"{Url}/topics/{topic}/generate",
            new { pageId = page, kinds = new[] { "basic", "short-answer", "multiple-choice" }, perPage = 5 });

        // The explain card was not asked for and the multiple-choice one is malformed; the last basic repeats a question.
        Assert.Equal(2, generated.Drafts.Count);
        Assert.Equal(2, generated.Invalid);
        Assert.Equal(1, generated.Repeated);
        Assert.Equal(1, generated.Parts);
        Assert.All(generated.Drafts, d => Assert.Equal("draft", d.Status));
        Assert.Contains("What is a topic?", _ai.LastText);
        Assert.Contains("p1", _ai.LastText);

        // Drafts stay out of the reviews and cannot be given a status.
        Assert.Single((await GetAsync<TodayNode>($"{Url}/today")).Cards);
        var setStatus = await _client.PostAsJsonAsync($"{Url}/cards/{generated.Drafts[0].Id}/status", new { status = "active" });
        Assert.Equal(HttpStatusCode.Conflict, setStatus.StatusCode);

        var accepted = await PostAsync<List<CardNode>>($"{Url}/topics/{topic}/drafts/accept", new { cardIds = new[] { generated.Drafts[0].Id } });
        Assert.Equal("active", Assert.Single(accepted).Status);
        Assert.Equal(2, (await GetAsync<TodayNode>($"{Url}/today")).Cards.Count);

        // An active card is not a draft: neither call changes anything.
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsJsonAsync($"{Url}/topics/{topic}/drafts/discard",
            new { cardIds = new[] { generated.Drafts[1].Id, generated.Drafts[0].Id } })).StatusCode);
        Assert.Equal(1, await PostAsync<int>($"{Url}/topics/{topic}/drafts/discard", new { cardIds = new[] { generated.Drafts[1].Id } }));
        Assert.DoesNotContain(await GetAsync<List<CardNode>>($"{Url}/topics/{topic}/cards"), c => c.Status == "draft");
    }

    [Fact]
    public async Task A_source_page_shows_as_changed_until_generated_or_marked_seen()
    {
        await AuthAsync("gen2");
        var (topic, page) = await TopicWithPageAsync();
        Assert.False((await PageAsync(topic, page)).Changed);

        _ai.Reply = Result<string>.Success("""{"cards": []}""");
        await PostAsync<GeneratedNode>($"{Url}/topics/{topic}/generate", new { pageId = page, kinds = new[] { "basic" }, perPage = 3 });
        var seen = await PageAsync(topic, page);
        Assert.Equal(seen.Version, seen.VersionSeen);
        Assert.False(seen.Changed);

        (await _client.PutAsJsonAsync($"/api/v1/notes/pages/{page}", new { title = "Kafka", content = Doc("Edited.") })).EnsureSuccessStatusCode();
        Assert.True((await PageAsync(topic, page)).Changed);

        Assert.Equal(1, await PostAsync<int>($"{Url}/topics/{topic}/pages/seen", new { pageIds = new[] { page, Guid.NewGuid() } }));
        Assert.False((await PageAsync(topic, page)).Changed);
    }

    [Fact]
    public async Task A_provider_failure_or_a_foreign_page_creates_nothing()
    {
        await AuthAsync("gen3");
        var (topic, page) = await TopicWithPageAsync();

        _ai.Reply = Result<string>.Failure([Error.Validation("Assistant.NotEnabled", "No assistant.")]);
        var failed = await _client.PostAsJsonAsync($"{Url}/topics/{topic}/generate", new { pageId = page, kinds = new[] { "basic" }, perPage = 3 });
        Assert.Equal(HttpStatusCode.BadRequest, failed.StatusCode);
        Assert.Contains("Assistant.NotEnabled", await failed.Content.ReadAsStringAsync());

        _ai.Reply = Result<string>.Success("not json");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync($"{Url}/topics/{topic}/generate", new { pageId = page, kinds = new[] { "basic" }, perPage = 3 })).StatusCode);
        Assert.Empty(await GetAsync<List<CardNode>>($"{Url}/topics/{topic}/cards"));
        Assert.Null((await PageAsync(topic, page)).VersionSeen);

        var elsewhere = await PostAsync<IdNode>("/api/v1/notes/pages", new { title = "Elsewhere", content = Doc("Other.") });
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync($"{Url}/topics/{topic}/generate", new { pageId = elsewhere.Id, kinds = new[] { "basic" }, perPage = 3 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync($"{Url}/topics/{topic}/generate", new { pageId = page, kinds = Array.Empty<string>(), perPage = 3 })).StatusCode);
    }

    private async Task<(Guid Topic, Guid Page)> TopicWithPageAsync()
    {
        var folder = await PostAsync<IdNode>("/api/v1/notes/folders", new { name = "Kafka" });
        var page = await PostAsync<IdNode>("/api/v1/notes/pages", new
        {
            title = "Kafka",
            folderId = folder.Id,
            content = new
            {
                version = 1,
                blocks = new object[]
                {
                    new { id = "h1", type = "heading", props = new { level = 2 }, content = new[] { new { text = "Partitions" } } },
                    new { id = "p1", type = "paragraph", content = new[] { new { text = "A topic is split into partitions." } } },
                    new { id = "p2", type = "paragraph", content = new[] { new { text = "Brokers listen on 9092." } } },
                },
            },
        });
        var topic = await PostAsync<IdNode>($"{Url}/topics", new { name = "Kafka" });
        await PostAsync<IdNode>($"{Url}/topics/{topic.Id}/sources", new { kind = "folder", notesId = folder.Id, includeChildren = false });
        return (topic.Id, page.Id);
    }

    [Fact]
    public async Task Typed_answers_are_graded_by_the_assistant_and_cards_show_their_source()
    {
        await AuthAsync("grade1");
        var (topic, page) = await TopicWithPageAsync();
        _ai.Reply = Result<string>.Success(Reply);
        var drafts = (await PostAsync<GeneratedNode>($"{Url}/topics/{topic}/generate",
            new { pageId = page, kinds = new[] { "basic", "short-answer" }, perPage = 5 })).Drafts;
        var shortAnswer = drafts.Single(d => d.Kind == "short-answer");
        await PostAsync<List<CardNode>>($"{Url}/topics/{topic}/drafts/accept", new { cardIds = new[] { shortAnswer.Id } });

        // An exact match is good without asking the Assistant.
        var calls = _ai.Calls;
        var exact = await PostAsync<CheckNode>($"{Url}/cards/{shortAnswer.Id}/check", new { answer = " 9092 " });
        Assert.Equal(("ai", "good", false), (exact.Grader, exact.SuggestedRating, exact.GraderFailed));
        Assert.Equal(calls, _ai.Calls);
        Assert.Equal(page, exact.SourcePageId);

        _ai.Reply = Result<string>.Success("```json\n{\"rating\": \"Hard\", \"feedback\": \" Close, the port is 9092. \"}\n```");
        var graded = await PostAsync<CheckNode>($"{Url}/cards/{shortAnswer.Id}/check", new { answer = "9093" });
        Assert.Equal(("hard", "Close, the port is 9092.", false), (graded.SuggestedRating, graded.Feedback, graded.GraderFailed));
        Assert.Contains("9093", _ai.LastText);

        // A failing or unreadable Assistant never blocks the review: no suggestion, the user rates alone.
        _ai.Reply = Result<string>.Failure([Error.Validation("Assistant.NotEnabled", "No assistant.")]);
        var failed = await PostAsync<CheckNode>($"{Url}/cards/{shortAnswer.Id}/check", new { answer = "9093" });
        Assert.Equal((null, true), (failed.SuggestedRating, failed.GraderFailed));
        _ai.Reply = Result<string>.Success("I think it is fine.");
        Assert.True((await PostAsync<CheckNode>($"{Url}/cards/{shortAnswer.Id}/check", new { answer = "9093" })).GraderFailed);

        // The excerpt is the card's blocks; a card written by hand gets its page with no blocks, or nothing without a page.
        var source = await GetAsync<CardSourceNode>($"{Url}/cards/{shortAnswer.Id}/source");
        Assert.Equal(page, source.PageId);
        Assert.Equal(["Brokers listen on 9092."], source.Blocks);
        var manual = await PostAsync<CardNode>($"{Url}/topics/{topic}/cards", new { kind = "basic", content = new { front = "f", back = "b" }, sourcePageId = page });
        Assert.Empty((await GetAsync<CardSourceNode>($"{Url}/cards/{manual.Id}/source")).Blocks);
        var loose = await PostAsync<CardNode>($"{Url}/topics/{topic}/cards", new { kind = "basic", content = new { front = "g", back = "b" } });
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/cards/{loose.Id}/source")).StatusCode);
    }

    private async Task<PageNode> PageAsync(Guid topic, Guid page) =>
        (await GetAsync<List<SourceNode>>($"{Url}/topics/{topic}/sources")).SelectMany(s => s.Pages).Single(p => p.PageId == page);

    private static object Doc(string text) => new { version = 1, blocks = new[] { new { id = "x1", type = "paragraph", content = new[] { new { text } } } } };

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record CardNode(Guid Id, string Kind, string Status);
    private sealed record GeneratedNode(List<CardNode> Drafts, int Invalid, int Repeated, int Parts);
    private sealed record TodayNode(List<IdNode> Cards);
    private sealed record SourceNode(List<PageNode> Pages);
    private sealed record CheckNode(string Grader, string? SuggestedRating, string? Feedback, bool GraderFailed, Guid? SourcePageId);
    private sealed record CardSourceNode(Guid PageId, string Title, List<string> Blocks);
    private sealed record PageNode(Guid PageId, long Version, long? VersionSeen, bool Changed);

    private sealed class FakeCompletion : ITextCompletion
    {
        public Result<string> Reply { get; set; } = Result<string>.Success("{\"cards\": []}");
        public string LastText { get; private set; } = string.Empty;
        public int Calls { get; private set; }

        public Task<Result<string>> CompleteAsync(Guid userId, string instruction, string text, CancellationToken ct = default)
        {
            Calls++;
            LastText = text;
            return Task.FromResult(Reply);
        }
    }
}
