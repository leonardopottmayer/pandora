using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Integrations.Abstractions.Models;
using Pottmayer.Pandora.Modules.Integrations.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.DeliverItems;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.ScoreItems;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Radar;

/// <summary>R5: the digest's discovery share, the Releases view, save to Notes and the YouTube subscriptions import.</summary>
[Collection("Integration")]
public sealed partial class RadarExtrasTests : IAsyncLifetime
{
    private const string Url = "/api/v1/radar";
    private const string ChatId = "555000999";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;

    public RadarExtrasTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddSingleton<ITextCompletion, TitleAi>();
            s.AddSingleton<IContentReader, NoReader>();
            s.AddSingleton<IExternalCredentialProvider, FakeCredentials>();
            s.AddSingleton<IYouTubeSubscriptions, FakeSubscriptions>();
        }));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_digest_keeps_a_share_for_a_discovery_and_releases_and_notes_work()
    {
        var userId = await AuthAsync("extras1");
        await LinkTelegramAsync(userId);
        var now = DateTimeOffset.UtcNow;
        FakeRadarPlugin.Feeds["test:extras"] =
        [
            FakeRadarPlugin.Item("good", "Good post", now.AddMinutes(-3)),
            FakeRadarPlugin.Item("near", "Near post", now.AddMinutes(-2)),
            FakeRadarPlugin.Item("far", "Far post", now.AddMinutes(-1)),
            FakeRadarPlugin.Item("rel", "Release 2.0 post", now.AddMinutes(-1)),
        ];
        var radar = await PostAsync<IdNode>($"{Url}/radars", new
        {
            name = "Extras", minRelevance = 70, discoveryShare = 50, digestMaxItems = 4, digestFrequency = "daily", digestTime = "00:00",
        });
        await PostAsync<object>($"{Url}/sources", new { radarId = radar.Id, plugin = FakeRadarPlugin.PluginKey, values = new { url = "test:extras" } });
        await SendAsync(new ScoreItemsCommand(new ScoreItemsInput()));

        var releases = await GetAsync<List<ItemNode>>($"{Url}/items?radarId={radar.Id}&releases=true");
        Assert.Equal("Release 2.0 post", Assert.Single(releases).Title);

        await SendAsync(new DeliverItemsCommand(new DeliverItemsInput()));
        await _factory.DrainOutboxAsync("radar", "channels");
        var digest = await DigestBodyAsync();
        Assert.Contains("Good post", digest);
        Assert.Contains("🔭 Near post", digest);
        Assert.DoesNotContain("Far post", digest);

        var items = await GetAsync<List<ItemNode>>($"{Url}/items?radarId={radar.Id}&showHidden=true");
        Assert.True(items.Single(i => i.Title == "Near post").Discovery);

        var good = items.Single(i => i.Title == "Good post");
        var saved = await PostAsync<NoteNode>($"{Url}/items/{good.Id}/notes", new { });
        Assert.Equal(saved.PageId, (await PostAsync<NoteNode>($"{Url}/items/{good.Id}/notes", new { })).PageId);
        Assert.True((await GetAsync<List<ItemNode>>($"{Url}/items?radarId={radar.Id}&saved=true")).Single().Saved);
    }

    [Fact]
    public async Task Youtube_subscriptions_are_followed_once()
    {
        await AuthAsync("extras2");
        var radar = await PostAsync<IdNode>($"{Url}/radars", new { name = "Videos" });
        var body = new { accountId = Guid.NewGuid() };

        Assert.Equal((2, 0), Tuple(await PostAsync<ImportNode>($"{Url}/radars/{radar.Id}/import/youtube", body)));
        Assert.Equal((0, 2), Tuple(await PostAsync<ImportNode>($"{Url}/radars/{radar.Id}/import/youtube", body)));
        var sources = await GetAsync<List<SourceNode>>($"{Url}/sources?radarId={radar.Id}");
        Assert.Equal(["Channel A", "Channel B"], sources.Select(s => s.Name).Order());
        Assert.All(sources, s => Assert.Equal("youtube", s.Plugin));
    }

    private static (int, int) Tuple(ImportNode n) => (n.Followed, n.AlreadyFollowed);

    private async Task SendAsync(ScoreItemsCommand command)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        Assert.True((await scope.ServiceProvider.GetRequiredService<ISender>().Send(command)).IsSuccess);
    }

    private async Task SendAsync(DeliverItemsCommand command)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        Assert.True((await scope.ServiceProvider.GetRequiredService<ISender>().Send(command)).IsSuccess);
    }

    private async Task<string> DigestBodyAsync()
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT body FROM channels.chn006_notification WHERE channel = 'telegram' AND recipient = $1 AND template_key = 'radar-digest'", conn);
        cmd.Parameters.AddWithValue(ChatId);
        return (string)(await cmd.ExecuteScalarAsync())!;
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

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"POST {url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record NoteNode(Guid PageId, string Title);
    private sealed record ImportNode(int Followed, int AlreadyFollowed);
    private sealed record SourceNode(Guid Id, string Name, string Plugin);
    private sealed record ItemNode(Guid Id, string Title, bool Discovery, bool Saved);

    [GeneratedRegex(@"^(\d+)\. (.+?)(?: — |$)", RegexOptions.Multiline)]
    private static partial Regex Numbered();

    /// <summary>Relevance by title: Good 90, Near 60, Far 10, Release 90 tagged release; quality 90.</summary>
    private sealed class TitleAi : ITextCompletion
    {
        public Task<Result<string>> CompleteAsync(Guid userId, string instruction, string text, CancellationToken ct = default)
        {
            if (!instruction.Contains("rank news")) return Task.FromResult(Result<string>.Success("""{"quality":90}"""));
            var scores = Numbered().Matches(text).Select(m =>
            {
                var title = m.Groups[2].Value;
                var relevance = title.StartsWith("Near") ? 60 : title.StartsWith("Far") ? 10 : 90;
                var tags = title.StartsWith("Release") ? "[\"release\"]" : "[]";
                return $$"""{"n":{{m.Groups[1].Value}},"relevance":{{relevance}},"summary":"About it","tags":{{tags}}}""";
            });
            return Task.FromResult(Result<string>.Success("[" + string.Join(",", scores) + "]"));
        }
    }

    private sealed class NoReader : IContentReader
    {
        public Task<string?> ReadAsync(string url, CancellationToken ct = default) => Task.FromResult<string?>(null);
    }

    private sealed class FakeCredentials : IExternalCredentialProvider
    {
        public Task<Result<ExternalAccessToken>> GetAccessTokenAsync(Guid userId, Guid accountId, CancellationToken ct = default) =>
            Task.FromResult(Result<ExternalAccessToken>.Success(new ExternalAccessToken("token", DateTimeOffset.UtcNow.AddHours(1), [])));

        public Task<Result<string>> GetApiKeyAsync(Guid userId, Guid accountId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<Result<PasswordCredential>> GetPasswordAsync(Guid userId, Guid accountId, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeSubscriptions : IYouTubeSubscriptions
    {
        public Task<IReadOnlyList<ResolvedSource>> ListAsync(string accessToken, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ResolvedSource>>(
            [
                Channel("UCaaaaaaaaaaaaaaaaaaaaaa", "Channel A"),
                Channel("UCbbbbbbbbbbbbbbbbbbbbbb", "Channel B"),
            ]);

        private static ResolvedSource Channel(string id, string name) => new(
            new Dictionary<string, string> { ["feedUrl"] = $"https://www.youtube.com/feeds/videos.xml?channel_id={id}", ["channelId"] = id }, name, null);
    }
}
