using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Study.Application.Reminders;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Study;

/// <summary>
/// Study E4 end to end: the settings, the limits a new topic takes from them, and the daily reminder, which goes
/// out once at its time and not on a day with nothing to review. Runs on the real clock, so the reminder time is
/// set a couple of minutes before now in the user's zone.
/// </summary>
[Collection("Integration")]
public sealed class StudyReminderTests : IAsyncLifetime
{
    private const string Url = "/api/v1/study";
    private const string ChatId = "555000777";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public StudyReminderTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Settings_default_then_feed_new_topics()
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "study-settings@example.com", "study-settings");

        var defaults = await SendAsync(HttpMethod.Get, $"{Url}/settings");
        Assert.False(defaults["reminderEnabled"]!.GetValue<bool>());
        Assert.Equal("08:00", defaults["reminderTime"]!.GetValue<string>());
        Assert.Equal(10, defaults["defaultNewCardsPerDay"]!.GetValue<int>());

        var bad = await _client.PutAsJsonAsync($"{Url}/settings", new { reminderEnabled = true, reminderTime = "25:00", defaultNewCardsPerDay = 5, defaultReviewsPerDay = 50 });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var saved = await SendAsync(HttpMethod.Put, $"{Url}/settings",
            new { reminderEnabled = true, reminderTime = "21:30", defaultNewCardsPerDay = 5, defaultReviewsPerDay = 50 });
        Assert.Equal("21:30", saved["reminderTime"]!.GetValue<string>());

        var topic = await SendAsync(HttpMethod.Post, $"{Url}/topics", new { name = "Redes" });
        Assert.Equal(5, topic["newCardsPerDay"]!.GetValue<int>());
        Assert.Equal(50, topic["reviewsPerDay"]!.GetValue<int>());
        var own = await SendAsync(HttpMethod.Post, $"{Url}/topics", new { name = "Kafka", newCardsPerDay = 3 });
        Assert.Equal(3, own["newCardsPerDay"]!.GetValue<int>());
    }

    [Fact]
    public async Task The_reminder_goes_out_once_at_its_time_and_not_when_nothing_is_due()
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "study-remind@example.com", "study-remind");
        var time = await DueTimeAsync();
        await SendAsync(HttpMethod.Put, $"{Url}/settings",
            new { reminderEnabled = true, reminderTime = time, defaultNewCardsPerDay = 10, defaultReviewsPerDay = 100 });
        var topic = await SendAsync(HttpMethod.Post, $"{Url}/topics", new { name = "Redes" });
        await LinkTelegramAsync(await UserOfAsync(Id(topic)));

        // Nothing to review: the day is handled without a message.
        Assert.Equal(0, await SweepAsync());

        // Moving the time (away and back, so it works right after midnight too) makes the day due again;
        // with two new cards it goes out once.
        foreach (var front in new[] { "TCP?", "UDP?" })
            await SendAsync(HttpMethod.Post, $"{Url}/topics/{Id(topic)}/cards", new { kind = "basic", content = new { front, back = "x" } });
        foreach (var moved in new[] { time == "12:00" ? "13:00" : "12:00", time })
            await SendAsync(HttpMethod.Put, $"{Url}/settings",
                new { reminderEnabled = true, reminderTime = moved, defaultNewCardsPerDay = 10, defaultReviewsPerDay = 100 });

        Assert.Equal(1, await SweepAsync());
        var rendered = await LatestTelegramAsync();
        Assert.Contains("2 cards para revisar hoje", rendered);
        Assert.Contains("Redes: 2", rendered);
        Assert.Equal(0, await SweepAsync());
    }

    /// <summary>A time some minutes ago in the user's zone ("00:00" right after midnight).</summary>
    private async Task<string> DueTimeAsync(int minutesAgo = 2)
    {
        using var scope = _factory.Services.CreateScope();
        var zone = scope.ServiceProvider.GetRequiredService<IEffectiveTimeZoneResolver>().ResolveDefault();
        var local = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime;
        var due = local.TimeOfDay < TimeSpan.FromMinutes(minutesAgo) ? local.Date : local.AddMinutes(-minutesAgo);
        return due.ToString("HH:mm");
    }

    private async Task<int> SweepAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new DispatchDueStudyRemindersCommand(new DispatchDueStudyRemindersInput()), CancellationToken.None);
        await _factory.DrainOutboxAsync("study", "channels");
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private async Task<Guid> UserOfAsync(Guid topicId)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT user_id FROM study.stu001_topic WHERE id = $1", conn);
        cmd.Parameters.AddWithValue(topicId);
        return (Guid)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task LinkTelegramAsync(Guid userId)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO channels.chn001_user_channel
                (user_id, channel, address, locale, is_verified, verified_at, is_enabled, metadata)
            VALUES ($1, 'telegram', $2, 'pt-BR', true, current_timestamp, true, '{}'::jsonb)
            """, conn);
        cmd.Parameters.AddWithValue(userId);
        cmd.Parameters.AddWithValue(ChatId);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<string> LatestTelegramAsync()
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            SELECT template_key, body FROM channels.chn006_notification
            WHERE channel = 'telegram' AND recipient = $1 ORDER BY created_at DESC LIMIT 1
            """, conn);
        cmd.Parameters.AddWithValue(ChatId);
        await using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "no telegram notification was queued");
        Assert.Equal("study.reminder.due", reader.GetString(0));
        // No buttons: the text is the body.
        return reader.GetString(1);
    }

    private async Task<JsonObject> SendAsync(HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = body is null ? null : JsonContent.Create(body) };
        var response = await _client.SendAsync(request);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {(int)response.StatusCode} {json}");
        return json!["data"]!.AsObject();
    }

    private static Guid Id(JsonNode node) => node["id"]!.GetValue<Guid>();
}
