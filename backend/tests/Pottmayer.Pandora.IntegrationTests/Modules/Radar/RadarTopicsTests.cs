using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.DeliverItems;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.FetchDueSources;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.ScoreItems;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Radar;

/// <summary>R4: a topic searches its plugins, the same news joins one story, the digest sends it once and the briefing is written.</summary>
[Collection("Integration")]
public sealed class RadarTopicsTests : IAsyncLifetime
{
    private const string Url = "/api/v1/radar";
    private const string ChatId = "555000888";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;
    private readonly StoryAi _ai = new();

    public RadarTopicsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddSingleton<ITextCompletion>(_ai);
            s.AddSingleton<IContentReader, NoReader>();
        }));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_topic_needs_search_plugins_and_its_results_show_the_search_as_source()
    {
        await AuthAsync("topic1");
        var radar = await PostAsync<IdNode>($"{Url}/radars", new { name = "News" });
        var refused = await _client.PostAsJsonAsync($"{Url}/topics", new { radarId = radar.Id, query = "dotnet", plugins = new[] { "rss" } });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);

        FakeRadarPlugin.Feeds["search:lançamento .NET"] = [FakeRadarPlugin.Item("t1", ".NET 11 is out", DateTimeOffset.UtcNow)];
        var topic = await PostAsync<TopicNode>($"{Url}/topics", new
        {
            radarId = radar.Id, query = "lançamento .NET", language = "pt", plugins = new[] { FakeRadarPlugin.PluginKey },
        });
        Assert.Equal((180, "digest"), (topic.IntervalMinutes, topic.Delivery));

        await FetchAsync();
        var item = Assert.Single(await ItemsAsync($"?radarId={radar.Id}"));
        Assert.Equal(("lançamento .NET", topic.Id), (item.SourceName, item.TopicId));
        Assert.Single(await GetAsync<List<TopicNode>>($"{Url}/topics?radarId={radar.Id}"));

        // Not due again before its interval.
        FakeRadarPlugin.Feeds["search:lançamento .NET"] = null;
        await FetchAsync();
        Assert.Equal("active", Assert.Single(await GetAsync<List<TopicNode>>($"{Url}/topics")).Status);
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Url}/topics/{topic.Id}")).StatusCode);
        Assert.Single(await ItemsAsync($"?radarId={radar.Id}"));
    }

    [Fact]
    public async Task The_same_news_joins_one_story_goes_once_in_the_digest_and_feeds_the_briefing()
    {
        var userId = await AuthAsync("topic2");
        await LinkTelegramAsync(userId);
        var now = DateTimeOffset.UtcNow;
        FakeRadarPlugin.Feeds["test:bbc"] = [FakeRadarPlugin.Item("bbc1", "Microsoft releases .NET 11", now.AddMinutes(-2))];
        FakeRadarPlugin.Feeds["test:g1"] = [FakeRadarPlugin.Item("g11", "Microsoft lança o .NET 11", now.AddMinutes(-1))];
        var radar = await PostAsync<IdNode>($"{Url}/radars", new
        {
            name = "News", groupStories = true, briefing = true, digestFrequency = "daily", digestTime = "00:00",
        });
        await PostAsync<object>($"{Url}/sources", new { radarId = radar.Id, plugin = FakeRadarPlugin.PluginKey, values = new { url = "test:bbc" } });
        await ScoreAsync(); // the first item starts the story
        await PostAsync<object>($"{Url}/sources", new { radarId = radar.Id, plugin = FakeRadarPlugin.PluginKey, values = new { url = "test:g1" } });
        await ScoreAsync(); // the second joins it

        Assert.Contains(_ai.QualityTexts, t => t.Contains("S1: .NET 11 released"));
        var items = await ItemsAsync($"?radarId={radar.Id}");
        Assert.Equal(2, items.Count);
        Assert.NotNull(items[0].StoryId);
        Assert.Equal(items[0].StoryId, items[1].StoryId);

        Assert.Single(await PostAsync<List<IdNode>>($"{Url}/radars/{radar.Id}/digest/preview", new { }));
        Assert.Equal(2, await DeliverAsync()); // the digest and the briefing
        var sent = await TelegramAsync();
        var digest = Assert.Single(sent, s => s.Template == "radar-digest").Rendered;
        Assert.Contains("1. ", digest);
        Assert.DoesNotContain("2. ", digest);
        Assert.Contains("Feed bbc", digest);
        Assert.Contains("Feed g1", digest);
        var briefing = Assert.Single(sent, s => s.Template == "radar-briefing").Rendered;
        Assert.Contains("• Microsoft shipped .NET 11 [1]", briefing);
        Assert.Contains("[1] https://example.com/", briefing);

        Assert.Equal(0, await DeliverAsync());
    }

    private async Task FetchAsync()
    {
        await using var scope = _host.Services.CreateAsyncScope();
        Assert.True((await scope.ServiceProvider.GetRequiredService<ISender>().Send(new FetchDueSourcesCommand(new FetchDueSourcesInput()))).IsSuccess);
    }

    private async Task ScoreAsync()
    {
        await using var scope = _host.Services.CreateAsyncScope();
        Assert.True((await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ScoreItemsCommand(new ScoreItemsInput()))).IsSuccess);
    }

    private async Task<int> DeliverAsync()
    {
        int sent;
        await using (var scope = _host.Services.CreateAsyncScope())
            sent = (await scope.ServiceProvider.GetRequiredService<ISender>().Send(new DeliverItemsCommand(new DeliverItemsInput()))).Value;
        await _factory.DrainOutboxAsync("radar", "channels");
        return sent;
    }

    private async Task<Guid> AuthAsync(string username)
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id FROM identity.idt001_user WHERE username = $1", conn);
        cmd.Parameters.AddWithValue(username);
        return (Guid)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task LinkTelegramAsync(Guid userId)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO channels.chn001_user_channel (user_id, channel, address, locale, is_verified, verified_at, is_enabled, metadata)
            VALUES ($1, 'telegram', $2, 'en', true, current_timestamp, true, '{}'::jsonb)
            """, conn);
        cmd.Parameters.AddWithValue(userId);
        cmd.Parameters.AddWithValue(ChatId);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<List<(string Template, string Rendered)>> TelegramAsync()
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT template_key, body FROM channels.chn006_notification WHERE channel = 'telegram' AND recipient = $1", conn);
        cmd.Parameters.AddWithValue(ChatId);
        await using var reader = await cmd.ExecuteReaderAsync();
        var sent = new List<(string, string)>();
        while (await reader.ReadAsync())
            sent.Add((reader.GetString(0), reader.GetString(1)));
        return sent;
    }

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"POST {url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private Task<List<ItemNode>> ItemsAsync(string qs) => GetAsync<List<ItemNode>>($"{Url}/items{qs}");

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record TopicNode(Guid Id, int IntervalMinutes, string Delivery, string Status);
    private sealed record ItemNode(Guid Id, string Title, string? SourceName, Guid? TopicId, Guid? StoryId);

    /// <summary>Everything relevant and good; the first news starts a story, the next joins S1; a fixed briefing.</summary>
    private sealed class StoryAi : ITextCompletion
    {
        public List<string> QualityTexts { get; } = [];

        public Task<Result<string>> CompleteAsync(Guid userId, string instruction, string text, CancellationToken ct = default)
        {
            string answer;
            if (instruction.Contains("rank news"))
                answer = "[" + string.Join(",", Enumerable.Range(1, 20).Select(n => $$"""{"n":{{n}},"relevance":90,"summary":"News"}""")) + "]";
            else if (instruction.Contains("daily briefing"))
                answer = "• Microsoft shipped .NET 11 [1]";
            else
            {
                QualityTexts.Add(text);
                answer = text.Contains("S1:") ? """{"quality":90,"story":1}""" : """{"quality":90,"story":".NET 11 released"}""";
            }
            return Task.FromResult(Result<string>.Success(answer));
        }
    }

    private sealed class NoReader : IContentReader
    {
        public Task<string?> ReadAsync(string url, CancellationToken ct = default) => Task.FromResult<string?>(null);
    }
}
