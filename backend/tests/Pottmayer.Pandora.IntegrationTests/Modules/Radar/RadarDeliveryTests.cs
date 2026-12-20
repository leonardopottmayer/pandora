using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.DeliverItems;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.ScoreItems;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Messaging.Broker.Dispatch;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Radar;

/// <summary>R3: a <c>now</c> item goes to Telegram once, its 👍 comes back as feedback, and a digest goes out once per slot.</summary>
[Collection("Integration")]
public sealed class RadarDeliveryTests : IAsyncLifetime
{
    private const string Url = "/api/v1/radar";
    private const string ChatId = "555000777";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;

    public RadarDeliveryTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddSingleton<ITextCompletion, PassingAi>();
            s.AddSingleton<IContentReader, NoReader>();
        }));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_now_item_reaches_telegram_once_and_its_thumbs_up_is_feedback()
    {
        var userId = await AuthAsync("deliver-now");
        await LinkTelegramAsync(userId);
        FakeRadarPlugin.Feeds["test:now"] = [FakeRadarPlugin.Item("v1", "New video: async streams", DateTimeOffset.UtcNow)];
        var radar = await PostAsync<IdNode>($"{Url}/radars", new { name = "Tech", digestFrequency = "off" });
        await PostAsync<object>($"{Url}/sources", new { radarId = radar.Id, plugin = FakeRadarPlugin.PluginKey, values = new { url = "test:now" }, delivery = "now" });

        await ScoreAsync();
        Assert.Equal(1, await DeliverAsync());
        var (template, rendered) = await LatestTelegramAsync();
        Assert.Equal("radar-now", template);
        Assert.Contains("New video: async streams", rendered);
        Assert.Equal(0, await DeliverAsync());

        var item = Assert.Single(await ItemsAsync($"?radarId={radar.Id}"));
        using (var scope = _host.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<IIntegrationEventDispatcher>().DispatchAsync(new InboundInteractionReceived(
                Guid.NewGuid(), DateTimeOffset.UtcNow, userId, "telegram", "radar", "feedback-up", item.Id.ToString()), CancellationToken.None);
        Assert.Equal("up", Assert.Single(await ItemsAsync($"?radarId={radar.Id}")).Feedback);
    }

    [Fact]
    public async Task A_digest_previews_then_goes_out_once_per_slot()
    {
        var userId = await AuthAsync("deliver-digest");
        await LinkTelegramAsync(userId);
        var now = DateTimeOffset.UtcNow;
        FakeRadarPlugin.Feeds["test:digest"] =
        [
            FakeRadarPlugin.Item("d1", "First post", now.AddMinutes(-2)),
            FakeRadarPlugin.Item("d2", "Second post", now.AddMinutes(-1)),
        ];
        // 00:00 daily: today's slot has always passed.
        var radar = await PostAsync<IdNode>($"{Url}/radars", new { name = "Tech", digestFrequency = "daily", digestTime = "00:00" });
        await PostAsync<object>($"{Url}/sources", new { radarId = radar.Id, plugin = FakeRadarPlugin.PluginKey, values = new { url = "test:digest" } });
        await ScoreAsync();

        Assert.Equal(2, (await PostAsync<List<IdNode>>($"{Url}/radars/{radar.Id}/digest/preview", new { })).Count);
        Assert.Equal(1, await DeliverAsync());
        var (template, rendered) = await LatestTelegramAsync();
        Assert.Equal("radar-digest", template);
        Assert.Contains("1. ", rendered);
        Assert.Contains("Second post", rendered);

        Assert.Equal(0, await DeliverAsync());
        Assert.Empty(await PostAsync<List<IdNode>>($"{Url}/radars/{radar.Id}/digest/preview", new { }));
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

    private async Task<(string Template, string Rendered)> LatestTelegramAsync()
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            SELECT template_key, rendered_payload::text FROM channels.chn006_notification
            WHERE channel = 'telegram' AND recipient = $1 ORDER BY created_at DESC LIMIT 1
            """, conn);
        cmd.Parameters.AddWithValue(ChatId);
        await using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "no telegram notification was queued");
        return (reader.GetString(0), System.Text.Json.JsonDocument.Parse(reader.GetString(1)).RootElement.ToString());
    }

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"POST {url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<IReadOnlyList<ItemNode>> ItemsAsync(string qs) =>
        (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<ItemNode>>>($"{Url}/items{qs}"))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record ItemNode(Guid Id, string Title, string? Feedback);

    /// <summary>Every item relevant and of good quality.</summary>
    private sealed class PassingAi : ITextCompletion
    {
        public Task<Result<string>> CompleteAsync(Guid userId, string instruction, string text, CancellationToken ct = default) =>
            Task.FromResult(Result<string>.Success(instruction.Contains("rank news")
                ? "[" + string.Join(",", Enumerable.Range(1, 20).Select(n => $$"""{"n":{{n}},"relevance":90,"summary":"Worth it"}""")) + "]"
                : """{"quality":90,"reason":"Dense"}"""));
    }

    private sealed class NoReader : IContentReader
    {
        public Task<string?> ReadAsync(string url, CancellationToken ct = default) => Task.FromResult<string?>(null);
    }
}
