using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.ScoreItems;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Radar;

/// <summary>R2 with a fake AI and a fake page reader: relevance in batches, quality for the relevant ones, hiding below the thresholds.</summary>
[Collection("Integration")]
public sealed class RadarScoringTests : IAsyncLifetime
{
    private const string Url = "/api/v1/radar";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;
    private readonly FakeAi _ai = new();
    private readonly FakeReader _reader = new();

    public RadarScoringTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddSingleton<ITextCompletion>(_ai);
            s.AddSingleton<IContentReader>(_reader);
        }));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Scores_relevance_then_quality_and_hides_what_falls_below()
    {
        await AuthAsync("score1");
        var now = DateTimeOffset.UtcNow;
        FakeRadarPlugin.Feeds["test:score"] =
        [
            FakeRadarPlugin.Item("good", "Announcing .NET 11", now.AddMinutes(-3)),
            FakeRadarPlugin.Item("off", "Best pasta recipes", now.AddMinutes(-2)),
            FakeRadarPlugin.Item("bait", "7 C# habits that will change your life", now.AddMinutes(-1)),
        ];
        var radar = await PostAsync<RadarNode>($"{Url}/radars", new { name = "Tech", interestProfile = ".NET and backend", minRelevance = 60, minQuality = 50 });
        await PostAsync<object>($"{Url}/sources", new { radarId = radar.Id, plugin = FakeRadarPlugin.PluginKey, values = new { url = "test:score" } });
        // Feedback the next relevance call learns from.
        var pasta = (await ItemsAsync($"?radarId={radar.Id}")).Single(i => i.Title == "Best pasta recipes");
        (await _client.PatchAsJsonAsync($"{Url}/items/{pasta.Id}", new { feedback = "down" })).EnsureSuccessStatusCode();

        _ai.Answer = (instruction, text) => instruction.Contains("rank news")
            ? Ok("""[{"n":1,"relevance":95,"summary":"S1","reason":"R1","tags":["dotnet"]},{"n":2,"relevance":5,"reason":"Off topic"},{"n":3,"relevance":80,"summary":"S3"}]""")
            : text.Contains("Announcing") ? Ok("""{"quality":90,"reason":"Dense"}""") : Ok("""{"quality":20,"reason":"Clickbait"}""");
        _reader.Text = "The full article text, long enough to judge.";

        Assert.Equal(3, await ScoreAsync()); // one relevance batch, two quality calls

        Assert.Contains("Disliked: Best pasta recipes", _ai.Texts[0]);
        Assert.Contains(_ai.Texts, t => t.Contains("The full article text"));
        var visible = await ItemsAsync($"?radarId={radar.Id}");
        var good = Assert.Single(visible);
        Assert.Equal(("Announcing .NET 11", 95, 90, "S1"), (good.Title, good.Relevance, good.Quality, good.Summary));
        Assert.Equal(["dotnet"], good.Tags);

        var all = await ItemsAsync($"?radarId={radar.Id}&showHidden=true");
        Assert.Equal(5, all.Single(i => i.Title == "Best pasta recipes").Relevance);
        Assert.Equal(("Clickbait", 20), (all.Single(i => i.Title.StartsWith("7 C#")).QualityReason, all.Single(i => i.Title.StartsWith("7 C#")).Quality));

        // Nothing left to score.
        Assert.Equal(0, await ScoreAsync());
    }

    [Fact]
    public async Task A_failing_ai_retries_once_then_gives_up()
    {
        await AuthAsync("score2");
        FakeRadarPlugin.Feeds["test:fail"] = [FakeRadarPlugin.Item("f", "Some post", DateTimeOffset.UtcNow)];
        var radar = await PostAsync<RadarNode>($"{Url}/radars", new { name = "Tech" });
        await PostAsync<object>($"{Url}/sources", new { radarId = radar.Id, plugin = FakeRadarPlugin.PluginKey, values = new { url = "test:fail" } });
        _ai.Answer = (_, _) => Result<string>.Failure([Error.Validation("Assistant.NoProfile", "No profile.")]);

        await ScoreAsync();
        Assert.Equal("new", Assert.Single(await ItemsAsync("")).Status);
        await ScoreAsync();
        var item = Assert.Single(await ItemsAsync(""));
        Assert.Equal(("failed", null), (item.Status, item.Relevance));
        Assert.Equal(0, await ScoreAsync());
    }

    private static Result<string> Ok(string json) => Result<string>.Success(json);

    private async Task<int> ScoreAsync()
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ScoreItemsCommand(new ScoreItemsInput()))).Value;
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"POST {url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<IReadOnlyList<ItemNode>> ItemsAsync(string qs) =>
        (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<ItemNode>>>($"{Url}/items{qs}"))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record RadarNode(Guid Id);
    private sealed record ItemNode(Guid Id, string Title, string Status, int? Relevance, int? Quality, string? Summary, string? QualityReason, List<string> Tags);

    private sealed class FakeAi : ITextCompletion
    {
        public Func<string, string, Result<string>> Answer { get; set; } = (_, _) => Result<string>.Success("[]");
        public List<string> Texts { get; } = [];

        public Task<Result<string>> CompleteAsync(Guid userId, string instruction, string text, CancellationToken ct = default)
        {
            Texts.Add(text);
            return Task.FromResult(Answer(instruction, text));
        }
    }

    private sealed class FakeReader : IContentReader
    {
        public string? Text { get; set; }
        public Task<string?> ReadAsync(string url, CancellationToken ct = default) => Task.FromResult(Text);
    }
}
