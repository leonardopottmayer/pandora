using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Pandora.Modules.Goals.Application.Reminders;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Messaging.Broker.Dispatch;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Goals;

/// <summary>
/// Goals G3 end to end: the reminder sweep sends a due time once and skips a goal already done (GO-15 to GO-17),
/// a reminder button logs its value (GO-19), and the Assistant logs and reads goals. Runs on the real clock, so a
/// goal's time is set a couple of minutes before now in the user's zone.
/// </summary>
[Collection("Integration")]
public sealed class GoalRemindersTests : IAsyncLifetime
{
    private const string Goals = "/api/v1/goals";
    private const string ChatId = "555000444";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GoalRemindersTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_due_reminder_goes_out_once_and_a_goal_already_done_is_skipped()
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "goal-remind@example.com", "goal-remind");
        var (zone, today, time) = await DueTimeAsync();

        var water = await PostAsync(Goals, Water(time));
        var read = await PostAsync(Goals, new
        {
            name = "Ler", kind = "check", shape = "recurring", rule = "at-least", period = "day", weekdays = 127, pace = false,
            display = "ring", target = 1, reminderTimes = new[] { time },
        });
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{Goals}/{Id(read)}/entries", new { occurredOn = today })).StatusCode);
        var userId = await UserOfAsync(Id(water));
        await LinkTelegramAsync(userId);

        Assert.Equal(1, await SweepAsync());
        var rendered = await LatestTelegramAsync();
        Assert.Contains("Água", rendered);
        Assert.Contains("250 ml", rendered);
        Assert.Contains("Faltam", rendered);

        // GO-17: the same slot does not go out twice.
        Assert.Equal(0, await SweepAsync());
    }

    [Fact]
    public async Task A_reminder_for_a_user_behind_utc_is_stored_as_utc()
    {
        // Npgsql only writes UTC instants to timestamptz: the slot, built in the user's zone, must be saved as UTC.
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "goal-saopaulo@example.com", "goal-saopaulo");
        var preferences = await _client.PutAsJsonAsync("/api/v1/identity/preferences", new
        {
            theme = "dark", language = "pt-BR", timeZone = "America/Sao_Paulo", weekStartsOn = "monday", palette = "default",
        });
        Assert.Equal(HttpStatusCode.OK, preferences.StatusCode);
        var (_, _, time) = await DueTimeAsync(TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"));
        await PostAsync(Goals, Water(time));

        Assert.Equal(1, await SweepAsync());
        Assert.Equal(0, await SweepAsync());
    }

    [Fact]
    public async Task A_reminder_button_logs_its_value_on_today()
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "goal-tap@example.com", "goal-tap");
        var (_, today, time) = await DueTimeAsync();
        var water = await PostAsync(Goals, Water(time));
        var userId = await UserOfAsync(Id(water));

        using (var scope = _factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<IIntegrationEventDispatcher>().DispatchAsync(new InboundInteractionReceived(
                Guid.NewGuid(), DateTimeOffset.UtcNow, userId, "telegram", "goals", "log", GoalButtonPayload.For(Id(water), 250)),
                CancellationToken.None);

        var entries = await GetArrayAsync($"{Goals}/entries?from={today}&to={today}&goalId={Id(water)}");
        Assert.Equal(250m, Assert.Single(entries)!["value"]!.Dec());
    }

    [Fact]
    public async Task The_assistant_logs_on_a_goal_and_says_how_the_goals_stand()
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "goal-ask@example.com", "goal-ask");
        var (zone, _, time) = await DueTimeAsync();
        var water = await PostAsync(Goals, Water(time));
        var context = new AssistantToolContext(await UserOfAsync(Id(water)), "pt-BR", zone);

        using var scope = _factory.Services.CreateScope();
        var tools = scope.ServiceProvider.GetServices<IAssistantTool>().ToDictionary(t => t.Descriptor.Name);

        var logged = await tools["log_goal_entry"].ExecuteAsync(context, Json("""{ "goal": "agua", "value": 500 }"""));
        Assert.True(logged.Success, logged.Message);
        var missing = await tools["log_goal_entry"].ExecuteAsync(context, Json("""{ "goal": "corrida", "value": 5 }"""));
        Assert.False(missing.Success);

        var today = await tools["goals_today"].ExecuteAsync(context, Json("{}"));
        Assert.True(today.Success, today.Message);
        Assert.Contains("Água: 500 ml de 2000 ml", today.Message);
    }

    private static object Water(string time) => new
    {
        name = "Água", kind = "quantity", shape = "recurring", rule = "at-least", period = "day", weekdays = 127, pace = false,
        display = "ring", unit = "ml", target = 2000, reminderTimes = new[] { time }, quickValues = new[] { 250m, 500m },
    };

    /// <summary>The user's zone, today and a time two minutes ago there ("00:00" right after midnight).</summary>
    private async Task<(TimeZoneInfo Zone, string Today, string Time)> DueTimeAsync(TimeZoneInfo? userZone = null)
    {
        using var scope = _factory.Services.CreateScope();
        var zone = userZone ?? scope.ServiceProvider.GetRequiredService<IEffectiveTimeZoneResolver>().ResolveDefault();
        var local = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime;
        var due = local.TimeOfDay < TimeSpan.FromMinutes(2) ? local.Date : local.AddMinutes(-2);
        return (zone, local.ToString("yyyy-MM-dd"), due.ToString("HH:mm"));
    }

    private async Task<int> SweepAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new DispatchDueGoalRemindersCommand(new DispatchDueGoalRemindersInput()), CancellationToken.None);
        await _factory.DrainOutboxAsync("goals", "channels");
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private async Task<Guid> UserOfAsync(Guid goalId)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT user_id FROM goals.goa001_goal WHERE id = $1", conn);
        cmd.Parameters.AddWithValue(goalId);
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
            SELECT template_key, rendered_payload::text FROM channels.chn006_notification
            WHERE channel = 'telegram' AND recipient = $1 ORDER BY created_at DESC LIMIT 1
            """, conn);
        cmd.Parameters.AddWithValue(ChatId);
        await using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "no telegram notification was queued");
        Assert.Equal("goals.reminder.due", reader.GetString(0));
        // The rendered payload is JSON: decode it so accents and "+" read as written.
        return JsonNode.Parse(reader.GetString(1))!.ToJsonString(new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    private async Task<JsonObject> PostAsync(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {(int)response.StatusCode} {json}");
        return json!["data"]!.AsObject();
    }

    private async Task<JsonArray> GetArrayAsync(string url) => (await _client.GetFromJsonAsync<JsonObject>(url))!["data"]!.AsArray();

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement;

    private static Guid Id(JsonNode node) => node["id"]!.GetValue<Guid>();
}
