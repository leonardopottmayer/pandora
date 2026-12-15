using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Study;

/// <summary>
/// Covers the Study endpoints end to end: a topic studying a Notes folder, cards of each kind, the review
/// session (check, answer, undo), switching the review method by replaying the log, and owner scoping.
/// </summary>
[Collection("Integration")]
public sealed class StudyTests : IAsyncLifetime
{
    private const string Url = "/api/v1/study";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;

    public StudyTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        // A second, test-only review method, to prove a topic can switch methods (spec §4.1).
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<IReviewScheduler, LadderScheduler>()));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_catalog_lists_what_the_screens_offer()
    {
        await AuthAsync("study0");
        var catalog = await GetAsync<CatalogNode>($"{Url}/catalog");
        Assert.Contains("fsrs", catalog.Schedulers);
        Assert.Contains("ladder", catalog.Schedulers);
        Assert.Equal(["basic", "explain", "multiple-choice", "short-answer"], catalog.Kinds.Select(k => k.Key).Order());
        Assert.Equal(["ai", "exact", "self"], catalog.Graders.Order());
    }

    [Fact]
    public async Task A_folder_source_covers_its_pages_subfolders_and_sub_pages()
    {
        await AuthAsync("study1");
        var folder = await PostAsync<IdNode>("/api/v1/notes/folders", new { name = "Kafka" });
        var sub = await PostAsync<IdNode>("/api/v1/notes/folders", new { name = "Consumers", parentId = folder.Id });
        var page = await PostAsync<IdNode>("/api/v1/notes/pages", new { title = "Partitions", folderId = folder.Id });
        await PostAsync<IdNode>("/api/v1/notes/pages", new { title = "Keys", parentId = page.Id });
        await PostAsync<IdNode>("/api/v1/notes/pages", new { title = "Groups", folderId = sub.Id });
        await PostAsync<IdNode>("/api/v1/notes/pages", new { title = "Elsewhere" });
        var topic = await CreateTopicAsync("Kafka");

        var flat = await PostAsync<SourceNode>($"{Url}/topics/{topic.Id}/sources", new { kind = "folder", notesId = folder.Id, includeChildren = false });
        Assert.Equal("Kafka", flat.Name);
        Assert.Equal(["Keys", "Partitions"], flat.Pages.Select(p => p.Title).Order());

        var duplicate = await _client.PostAsJsonAsync($"{Url}/topics/{topic.Id}/sources", new { kind = "folder", notesId = folder.Id, includeChildren = true });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Url}/topics/{topic.Id}/sources/{flat.Id}")).StatusCode);
        var deep = await PostAsync<SourceNode>($"{Url}/topics/{topic.Id}/sources", new { kind = "folder", notesId = folder.Id, includeChildren = true });
        Assert.Equal(["Groups", "Keys", "Partitions"], deep.Pages.Select(p => p.Title).Order());

        // A folder deleted in Notes leaves the source unavailable, not an error.
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"/api/v1/notes/folders/{folder.Id}")).StatusCode);
        var sources = await GetAsync<List<SourceNode>>($"{Url}/topics/{topic.Id}/sources");
        Assert.False(Assert.Single(sources).Available);
    }

    [Fact]
    public async Task A_source_must_be_a_folder_or_page_the_user_can_read()
    {
        await AuthAsync("study2-owner");
        var folder = await PostAsync<IdNode>("/api/v1/notes/folders", new { name = "Private" });

        await AuthAsync("study2");
        var topic = await CreateTopicAsync("Mine");
        var foreign = await _client.PostAsJsonAsync($"{Url}/topics/{topic.Id}/sources", new { kind = "folder", notesId = folder.Id, includeChildren = false });
        Assert.Equal(HttpStatusCode.BadRequest, foreign.StatusCode);
    }

    [Fact]
    public async Task Review_a_card_then_undo_the_answer()
    {
        await AuthAsync("study3");
        var topic = await CreateTopicAsync("CQRS");
        var card = await PostAsync<CardNode>($"{Url}/topics/{topic.Id}/cards",
            new { kind = "basic", content = new { front = "What is CQRS?", back = "Separate reads from writes." } });

        var today = await GetAsync<TodayNode>($"{Url}/today");
        var item = Assert.Single(today.Cards);
        Assert.True(item.IsNew);
        Assert.Equal("What is CQRS?", item.Prompt["front"]!.GetValue<string>());
        Assert.Null(item.Prompt["back"]);

        var check = await PostAsync<CheckNode>($"{Url}/cards/{card.Id}/check", new { answer = (string?)null });
        Assert.Equal("self", check.Grader);
        Assert.Null(check.SuggestedRating);
        Assert.Equal("Separate reads from writes.", check.Content["back"]!.GetValue<string>());

        var answer = await PostAsync<AnswerNode>($"{Url}/cards/{card.Id}/reviews", new { rating = "good", durationMs = 4200 });
        Assert.InRange((answer.DueAt - DateTimeOffset.UtcNow).TotalDays, 1.9, 2.1);
        Assert.Empty((await GetAsync<TodayNode>($"{Url}/today")).Cards);
        Assert.Equal(1, (await GetAsync<TodayNode>($"{Url}/today")).ReviewedToday);

        var undone = await PostAsync<CardNode>($"{Url}/reviews/{answer.ReviewId}/undo", new { });
        Assert.Equal(0, undone.Reps);
        Assert.True(Assert.Single((await GetAsync<TodayNode>($"{Url}/today")).Cards).IsNew);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PostAsJsonAsync($"{Url}/reviews/{answer.ReviewId}/undo", new { })).StatusCode);
    }

    [Fact]
    public async Task Exact_grades_choices_and_again_brings_the_card_back_today()
    {
        await AuthAsync("study4");
        var topic = await CreateTopicAsync("Primes");
        var card = await PostAsync<CardNode>($"{Url}/topics/{topic.Id}/cards",
            new { kind = "multiple-choice", content = new { question = "Pick the primes", options = new[] { "2", "4", "5" }, correct = new[] { 0, 2 } } });
        Assert.Equal("exact", card.Grader);

        Assert.Equal("again", (await PostAsync<CheckNode>($"{Url}/cards/{card.Id}/check", new { answer = "0" })).SuggestedRating);
        Assert.Equal("good", (await PostAsync<CheckNode>($"{Url}/cards/{card.Id}/check", new { answer = "2,0" })).SuggestedRating);

        var before = DateTimeOffset.UtcNow;
        var answered = await PostAsync<AnswerNode>($"{Url}/cards/{card.Id}/reviews", new { rating = "again", answer = "0", suggestedRating = "again" });
        Assert.InRange(answered.DueAt, before, before.AddMinutes(30));
        // Today runs to the user's midnight (UTC here): a miss just before it comes back tomorrow instead.
        var today = (await GetAsync<TodayNode>($"{Url}/today")).Cards;
        if (answered.DueAt.UtcDateTime.Date == before.UtcDateTime.Date) Assert.False(Assert.Single(today).IsNew);
        else Assert.Empty(today);
    }

    [Fact]
    public async Task Invalid_cards_and_ratings_are_refused()
    {
        await AuthAsync("study5");
        var topic = await CreateTopicAsync("Bad");

        var noBack = await _client.PostAsJsonAsync($"{Url}/topics/{topic.Id}/cards", new { kind = "basic", content = new { front = "x" } });
        Assert.Equal(HttpStatusCode.BadRequest, noBack.StatusCode);
        var unknownKind = await _client.PostAsJsonAsync($"{Url}/topics/{topic.Id}/cards", new { kind = "essay", content = new { } });
        Assert.Equal(HttpStatusCode.BadRequest, unknownKind.StatusCode);

        var card = await PostAsync<CardNode>($"{Url}/topics/{topic.Id}/cards", new { kind = "basic", content = new { front = "f", back = "b" } });
        var badRating = await _client.PostAsJsonAsync($"{Url}/cards/{card.Id}/reviews", new { rating = "perfect" });
        Assert.Equal(HttpStatusCode.BadRequest, badRating.StatusCode);

        await PostAsync<CardNode>($"{Url}/cards/{card.Id}/status", new { status = "suspended" });
        Assert.Empty((await GetAsync<TodayNode>($"{Url}/today")).Cards);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsJsonAsync($"{Url}/cards/{card.Id}/reviews", new { rating = "good" })).StatusCode);
    }

    [Fact]
    public async Task Switching_the_review_method_replays_the_log_and_switching_back_restores_it()
    {
        await AuthAsync("study6");
        var topic = await CreateTopicAsync("Switch");
        var card = await PostAsync<CardNode>($"{Url}/topics/{topic.Id}/cards", new { kind = "basic", content = new { front = "f", back = "b" } });
        var answer = await PostAsync<AnswerNode>($"{Url}/cards/{card.Id}/reviews", new { rating = "good" });

        await UpdateTopicAsync(topic.Id, "ladder");
        var onLadder = Assert.Single(await GetAsync<List<CardNode>>($"{Url}/topics/{topic.Id}/cards"));
        Assert.InRange((onLadder.DueAt!.Value - answer.DueAt).TotalDays, -1.01, -0.99); // FSRS gave 2 days, the ladder 1
        Assert.Equal(1, onLadder.Reps);

        await UpdateTopicAsync(topic.Id, "fsrs");
        Assert.Equal(answer.DueAt, Assert.Single(await GetAsync<List<CardNode>>($"{Url}/topics/{topic.Id}/cards")).DueAt);

        var unknown = await _client.PutAsJsonAsync($"{Url}/topics/{topic.Id}", TopicBody("nope"));
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
    }

    [Fact]
    public async Task Another_user_never_sees_a_topic_or_card()
    {
        await AuthAsync("study7-owner");
        var topic = await CreateTopicAsync("Mine");
        var card = await PostAsync<CardNode>($"{Url}/topics/{topic.Id}/cards", new { kind = "basic", content = new { front = "f", back = "b" } });

        await AuthAsync("study7-intruder");
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/topics/{topic.Id}/cards")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PostAsJsonAsync($"{Url}/cards/{card.Id}/check", new { answer = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Url}/topics/{topic.Id}")).StatusCode);
        Assert.Empty(await GetAsync<List<TopicNode>>($"{Url}/topics"));
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private Task<TopicNode> CreateTopicAsync(string name) => PostAsync<TopicNode>($"{Url}/topics", new { name });

    private static object TopicBody(string schedulerKey) =>
        new { name = "Switch", newCardsPerDay = 10, reviewsPerDay = 100, schedulerKey };

    private async Task UpdateTopicAsync(Guid id, string schedulerKey) =>
        (await _client.PutAsJsonAsync($"{Url}/topics/{id}", TopicBody(schedulerKey))).EnsureSuccessStatusCode();

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record CatalogNode(List<string> Schedulers, List<KindNode> Kinds, List<string> Graders);
    private sealed record KindNode(string Key, string DefaultGrader);
    private sealed record TopicNode(Guid Id, string Name, string SchedulerKey);
    private sealed record SourceNode(Guid Id, string Kind, bool Available, string? Name, List<PageNode> Pages);
    private sealed record PageNode(Guid PageId, string Title);
    private sealed record CardNode(Guid Id, string Kind, string Grader, string Status, DateTimeOffset? DueAt, int Reps);
    private sealed record TodayNode(List<TodayCardNode> Cards, int MoreDue, int MoreNew, int ReviewedToday, int Streak);
    private sealed record TodayCardNode(Guid CardId, Guid TopicId, string Kind, JsonObject Prompt, bool IsNew);
    private sealed record CheckNode(string Grader, string? SuggestedRating, string? Feedback, JsonObject Content);
    private sealed record AnswerNode(Guid ReviewId, DateTimeOffset DueAt, int Reps, int Lapses);

    /// <summary>Test-only second method: 1, 3, 7… days, again resets.</summary>
    private sealed class LadderScheduler : IReviewScheduler
    {
        private static readonly int[] Days = [1, 3, 7, 14, 30, 60];

        public string Key => "ladder";
        public JsonObject DefaultParameters => [];

        public ScheduleState Initial(DateTimeOffset now, JsonObject parameters) => new(now, new JsonObject { ["step"] = -1 });

        public ScheduleState Next(ScheduleState current, Rating rating, DateTimeOffset reviewedAt, JsonObject parameters)
        {
            var step = rating == Rating.Again ? 0 : Math.Min(current.Data["step"]!.GetValue<int>() + 1, Days.Length - 1);
            return new ScheduleState(reviewedAt.AddDays(Days[step]), new JsonObject { ["step"] = step });
        }
    }
}
