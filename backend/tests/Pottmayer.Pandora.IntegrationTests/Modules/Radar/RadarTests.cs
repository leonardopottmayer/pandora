using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.FetchDueSources;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Radar;

/// <summary>
/// Covers R1 end to end with an in-process feed: radars, following and resolving, the first fetch skipping the
/// archive, dedupe across fetches and radars, the cheap filter, marks, failures and owner scoping.
/// </summary>
[Collection("Integration")]
public sealed class RadarTests : IAsyncLifetime
{
    private const string Url = "/api/v1/radar";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public RadarTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static DateTimeOffset Now => DateTimeOffset.UtcNow;

    [Fact]
    public async Task Following_brings_new_items_only_and_never_twice()
    {
        await AuthAsync("radar1");
        FakeRadarPlugin.Feeds["test:blog1"] =
        [
            FakeRadarPlugin.Item("new", "New post", Now.AddHours(-2)),
            FakeRadarPlugin.Item("old", "From the archive", Now.AddDays(-30)),
        ];
        var radar = await CreateRadarAsync("Tech");

        var source = await FollowAsync(radar.Id, "test:blog1");
        Assert.Equal("Feed blog1", source.Name);
        Assert.Equal("active", source.Status);
        Assert.NotNull(source.LastFetchedAt);

        var items = await ItemsAsync($"?radarId={radar.Id}");
        var item = Assert.Single(items);
        Assert.Equal("New post", item.Title);
        Assert.Equal("https://example.com/new", item.Url);
        Assert.Equal("Feed blog1", item.SourceName);

        // A second fetch, and the same post with another tracking tag, add nothing.
        FakeRadarPlugin.Feeds["test:blog1"] =
        [
            FakeRadarPlugin.Item("new", "New post", Now.AddHours(-2), url: "https://example.com/new?utm_medium=feed"),
            FakeRadarPlugin.Item("newer", "Newer post", Now),
        ];
        Assert.Equal(1, await FetchAsync(source.Id));
        Assert.Equal(["Newer post", "New post"], (await ItemsAsync($"?radarId={radar.Id}")).Select(i => i.Title));
    }

    [Fact]
    public async Task An_item_in_two_radars_is_stored_once()
    {
        await AuthAsync("radar2");
        FakeRadarPlugin.Feeds["test:shared"] = [FakeRadarPlugin.Item("shared", "Shared post", Now)];
        var tech = await CreateRadarAsync("Tech");
        var news = await CreateRadarAsync("News");

        await FollowAsync(tech.Id, "test:shared");
        await FollowAsync(news.Id, "test:shared");

        var inTech = Assert.Single(await ItemsAsync($"?radarId={tech.Id}"));
        var inNews = Assert.Single(await ItemsAsync($"?radarId={news.Id}"));
        Assert.Equal(inTech.ItemId, inNews.ItemId);
        Assert.NotEqual(inTech.Id, inNews.Id);
    }

    [Fact]
    public async Task The_cheap_filter_hides_shorts_and_blocked_words_and_says_why()
    {
        await AuthAsync("radar3");
        FakeRadarPlugin.Feeds["test:channel"] =
        [
            FakeRadarPlugin.Item("video", "Long video about .NET", Now),
            FakeRadarPlugin.Item("short", "A short", Now, new ItemExtra(IsShort: true)),
            FakeRadarPlugin.Item("coin", "Crypto news", Now),
        ];
        var radar = await CreateRadarAsync("Tech", blocked: ["crypto"], mustHave: [".NET"]);

        await FollowAsync(radar.Id, "test:channel", new { noShorts = true });

        var visible = Assert.Single(await ItemsAsync($"?radarId={radar.Id}"));
        Assert.Equal("Long video about .NET", visible.Title);
        Assert.True(visible.MustHave);

        var all = await ItemsAsync($"?radarId={radar.Id}&showHidden=true");
        Assert.Equal("short", all.Single(i => i.Title == "A short").FilterReason);
        Assert.Equal("blocked:crypto", all.Single(i => i.Title == "Crypto news").FilterReason);
        Assert.All(all.Where(i => i.FilterReason is not null), i => Assert.Equal("filtered", i.Status));
    }

    [Fact]
    public async Task Marks_feedback_saved_and_read()
    {
        await AuthAsync("radar4");
        FakeRadarPlugin.Feeds["test:marks"] = [FakeRadarPlugin.Item("m", "Mark me", Now)];
        var radar = await CreateRadarAsync("Tech");
        await FollowAsync(radar.Id, "test:marks");
        var item = Assert.Single(await ItemsAsync(""));

        var marked = await MarkAsync(item.Id, new { feedback = "up", saved = true, read = true });
        Assert.Equal(("up", true), (marked.Feedback, marked.Saved));
        Assert.NotNull(marked.ReadAt);
        Assert.Single(await ItemsAsync("?saved=true"));
        Assert.Empty(await ItemsAsync("?unread=true"));

        var cleared = await MarkAsync(item.Id, new { feedback = "none" });
        Assert.Null(cleared.Feedback);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PatchAsJsonAsync($"{Url}/items/{item.Id}", new { feedback = "love" })).StatusCode);
    }

    [Fact]
    public async Task A_failing_source_is_paused_after_five_failures_with_its_error()
    {
        await AuthAsync("radar5");
        FakeRadarPlugin.Feeds["test:down"] = [];
        var radar = await CreateRadarAsync("Tech");
        var source = await FollowAsync(radar.Id, "test:down");

        FakeRadarPlugin.Feeds["test:down"] = null;
        for (var i = 0; i < 5; i++) await FetchAsync(source.Id);

        var after = Assert.Single(await SourcesAsync(radar.Id));
        Assert.Equal("paused", after.Status);
        Assert.Equal(5, after.FailureCount);
        Assert.Contains("503", after.LastError);

        // The job leaves a paused source alone.
        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new FetchDueSourcesCommand(new FetchDueSourcesInput()));
        Assert.Equal(5, Assert.Single(await SourcesAsync(radar.Id)).FailureCount);
    }

    [Fact]
    public async Task Resolving_guesses_the_plugin_and_refuses_the_unknown()
    {
        await AuthAsync("radar6");
        FakeRadarPlugin.Feeds["test:guess"] = [];

        var resolved = await _client.PostAsJsonAsync($"{Url}/sources/resolve", new { values = new { input = "test:guess" } });
        resolved.EnsureSuccessStatusCode();
        var body = (await resolved.Content.ReadFromJsonAsync<Envelope<ResolvedNode>>())!.Data;
        Assert.Equal((FakeRadarPlugin.PluginKey, "Feed guess"), (body.Plugin, body.Name));

        var unknown = await _client.PostAsJsonAsync($"{Url}/sources/resolve", new { values = new { input = "nothing to see" } });
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);

        var radar = await CreateRadarAsync("Tech");
        await FollowAsync(radar.Id, "test:guess");
        var again = await _client.PostAsJsonAsync($"{Url}/sources", new { radarId = radar.Id, plugin = FakeRadarPlugin.PluginKey, values = new { url = "test:guess" } });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Another_users_radar_sources_and_items_are_not_found()
    {
        await AuthAsync("radar-owner");
        FakeRadarPlugin.Feeds["test:mine"] = [FakeRadarPlugin.Item("mine", "Mine", Now)];
        var radar = await CreateRadarAsync("Mine");
        var source = await FollowAsync(radar.Id, "test:mine");
        var item = Assert.Single(await ItemsAsync(""));

        await AuthAsync("radar-intruder");
        Assert.Empty(await ItemsAsync(""));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync($"{Url}/radars/{radar.Id}", new { name = "Taken" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Url}/sources/{source.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PatchAsJsonAsync($"{Url}/items/{item.Id}", new { saved = true })).StatusCode);
        var follow = await _client.PostAsJsonAsync($"{Url}/sources", new { radarId = radar.Id, plugin = FakeRadarPlugin.PluginKey, values = new { url = "test:mine" } });
        Assert.Equal(HttpStatusCode.NotFound, follow.StatusCode);
    }

    [Fact]
    public async Task Archiving_a_radar_pauses_its_sources()
    {
        await AuthAsync("radar7");
        FakeRadarPlugin.Feeds["test:archive"] = [];
        var radar = await CreateRadarAsync("Old");
        await FollowAsync(radar.Id, "test:archive");

        (await _client.DeleteAsync($"{Url}/radars/{radar.Id}")).EnsureSuccessStatusCode();

        Assert.Empty((await _client.GetFromJsonAsync<Envelope<IReadOnlyList<RadarNode>>>($"{Url}/radars"))!.Data);
        Assert.Equal("paused", Assert.Single(await SourcesAsync(radar.Id)).Status);
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<RadarNode> CreateRadarAsync(string name, string[]? blocked = null, string[]? mustHave = null)
    {
        var response = await _client.PostAsJsonAsync($"{Url}/radars", new { name, blocked, mustHave });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<RadarNode>>())!.Data;
    }

    private async Task<SourceNode> FollowAsync(Guid radarId, string address, object? filters = null)
    {
        var response = await _client.PostAsJsonAsync($"{Url}/sources", new
        {
            radarId, plugin = FakeRadarPlugin.PluginKey, values = new { url = address }, filters, delivery = "digest", intervalMinutes = 60,
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<SourceNode>>())!.Data;
    }

    private async Task<int> FetchAsync(Guid sourceId)
    {
        var response = await _client.PostAsync($"{Url}/sources/{sourceId}/fetch", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<int>>())!.Data;
    }

    private async Task<IReadOnlyList<SourceNode>> SourcesAsync(Guid radarId) =>
        (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<SourceNode>>>($"{Url}/sources?radarId={radarId}"))!.Data;

    private async Task<IReadOnlyList<ItemNode>> ItemsAsync(string qs) =>
        (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<ItemNode>>>($"{Url}/items{qs}"))!.Data;

    private async Task<ItemNode> MarkAsync(Guid id, object body)
    {
        var response = await _client.PatchAsJsonAsync($"{Url}/items/{id}", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<ItemNode>>())!.Data;
    }

    private sealed record Envelope<T>(T Data);
    private sealed record RadarNode(Guid Id, string Name);
    private sealed record ResolvedNode(string Plugin, string Name);
    private sealed record SourceNode(Guid Id, string Name, string Status, int FailureCount, string? LastError, DateTimeOffset? LastFetchedAt);
    private sealed record ItemNode(
        Guid Id, Guid ItemId, string Title, string Url, string? SourceName, string Status, string? FilterReason, bool MustHave, string? Feedback,
        bool Saved, DateTimeOffset? ReadAt);
}
