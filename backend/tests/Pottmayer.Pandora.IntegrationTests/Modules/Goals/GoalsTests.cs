using System.Net;
using System.Net.Http.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Goals;

/// <summary>
/// Covers the goal endpoints end to end: create with GO-1 validation, entries (GO-3, a check once per day), target
/// periods (GO-4), archive, delete with its entries, and owner scoping.
/// </summary>
[Collection("Integration")]
public sealed class GoalsTests : IAsyncLifetime
{
    private const string Url = "/api/v1/goals";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GoalsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static object Water => new
    {
        name = "Água", kind = "quantity", shape = "recurring", rule = "at-least", period = "day", unit = "L",
        color = "#1677ff", icon = "drop", weekdays = 127, pace = true, display = "ring", target = 3,
    };

    [Fact]
    public async Task Create_log_and_list_entries()
    {
        await AuthAsync("goal1");

        var goal = await CreateAsync(Water);
        Assert.Equal("quantity", goal.Kind);
        Assert.Equal(3m, Assert.Single(goal.Targets).Target);

        var today = Assert.Single(goal.Targets).StartsOn;
        Assert.Equal(HttpStatusCode.OK, (await AddEntryAsync(goal.Id, new { occurredOn = today, occurredAt = "08:10", value = 0.5 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AddEntryAsync(goal.Id, new { occurredOn = today.AddDays(-1), value = 2.75, note = "esqueci" })).StatusCode);

        var entries = await EntriesAsync(today.AddDays(-7), today);
        Assert.Equal([2.75m, 0.5m], entries.Select(e => e.Value));
    }

    [Fact]
    public async Task Rejects_mixed_shapes_future_entries_and_bad_values()
    {
        await AuthAsync("goal2");

        var mixed = await _client.PostAsJsonAsync(Url, new
        {
            name = "Peso", kind = "value", shape = "deadline", rule = "at-least", unit = "kg", weekdays = 127, pace = false,
            display = "bar", deadline = "2099-01-01", target = 78,
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, mixed.StatusCode);

        var goal = await CreateAsync(Water);
        var today = goal.StartsOn;
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await AddEntryAsync(goal.Id, new { occurredOn = today.AddDays(1), value = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await AddEntryAsync(goal.Id, new { occurredOn = today, value = 0 })).StatusCode);
    }

    [Fact]
    public async Task A_check_goal_takes_one_entry_per_day()
    {
        await AuthAsync("goal3");

        var goal = await CreateAsync(new
        {
            name = "Treinar", kind = "check", shape = "recurring", rule = "at-least", period = "week", weekdays = 127, pace = true,
            display = "bar", target = 4,
        });

        Assert.Equal(HttpStatusCode.OK, (await AddEntryAsync(goal.Id, new { occurredOn = goal.StartsOn })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await AddEntryAsync(goal.Id, new { occurredOn = goal.StartsOn })).StatusCode);
    }

    [Fact]
    public async Task Update_changes_the_first_target_in_place_on_the_start_day()
    {
        await AuthAsync("goal4");
        var goal = await CreateAsync(Water);

        // A later day than today is clamped to today, which is the goal's start: the first target changes in place.
        var response = await _client.PutAsJsonAsync($"{Url}/{goal.Id}", new
        {
            name = "Beber água", unit = "L", color = "#1677ff", icon = "drop", weekdays = 31, pace = true, display = "bar",
            target = 2.5, targetFrom = goal.StartsOn.AddDays(10),
        });
        response.EnsureSuccessStatusCode();
        var updated = (await response.Content.ReadFromJsonAsync<Envelope<GoalNode>>())!.Data;

        Assert.Equal("Beber água", updated.Name);
        Assert.Equal(31, updated.Weekdays);
        Assert.Equal(2.5m, Assert.Single(updated.Targets).Target);
    }

    [Fact]
    public async Task Archive_hides_it_and_delete_removes_its_entries()
    {
        await AuthAsync("goal5");
        var goal = await CreateAsync(Water);
        await AddEntryAsync(goal.Id, new { occurredOn = goal.StartsOn, value = 1 });

        (await _client.PostAsync($"{Url}/{goal.Id}/archive", null)).EnsureSuccessStatusCode();
        Assert.Empty(await ListAsync(""));
        Assert.Single(await ListAsync("?archived=true"));

        (await _client.DeleteAsync($"{Url}/{goal.Id}")).EnsureSuccessStatusCode();
        Assert.Empty(await ListAsync("?archived=true"));
        Assert.Empty(await EntriesAsync(goal.StartsOn, goal.StartsOn));
    }

    [Fact]
    public async Task Another_users_goal_is_not_found()
    {
        await AuthAsync("goal-owner");
        var goal = await CreateAsync(Water);

        await AuthAsync("goal-intruder");
        Assert.Equal(HttpStatusCode.NotFound, (await AddEntryAsync(goal.Id, new { occurredOn = goal.StartsOn, value = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Url}/{goal.Id}")).StatusCode);
        Assert.Empty(await ListAsync(""));
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<GoalNode> CreateAsync(object body)
    {
        var response = await _client.PostAsJsonAsync(Url, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<GoalNode>>())!.Data;
    }

    private Task<HttpResponseMessage> AddEntryAsync(Guid goalId, object body) => _client.PostAsJsonAsync($"{Url}/{goalId}/entries", body);

    private async Task<IReadOnlyList<GoalNode>> ListAsync(string qs)
        => (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<GoalNode>>>($"{Url}{qs}"))!.Data;

    private async Task<IReadOnlyList<EntryNode>> EntriesAsync(DateOnly from, DateOnly to)
        => (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<EntryNode>>>($"{Url}/entries?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record GoalNode(Guid Id, string Name, string Kind, short Weekdays, DateOnly StartsOn, IReadOnlyList<TargetNode> Targets);
    private sealed record TargetNode(DateOnly StartsOn, decimal Target, decimal? TargetMax);
    private sealed record EntryNode(Guid Id, Guid GoalId, DateOnly OccurredOn, decimal Value, string? Note);
}
