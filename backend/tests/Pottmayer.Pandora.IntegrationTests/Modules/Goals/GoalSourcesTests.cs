using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Goals;

/// <summary>
/// Goals G2 end to end: a goal follows a Finances budget (its spending and its amounts, GO-11), contributions
/// (GO-12) or an account balance (GO-13); the source is checked at creation and takes no entries (GO-10).
/// </summary>
[Collection("Integration")]
public sealed class GoalSourcesTests : IAsyncLifetime
{
    private const string Goals = "/api/v1/goals";
    private const string Finances = "/api/v1/finances";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GoalSourcesTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_budget_goal_follows_the_budget_without_a_copy()
    {
        await AuthAsync("goal-budget");
        var account = Id(await PostAsync($"{Finances}/accounts", new { name = "Checking", type = "checking", currency = "BRL", displayOrder = 0, openingBalance = 1000m }));
        var food = Id(await PostAsync($"{Finances}/categories", new { name = "Food", nature = "expense", displayOrder = 1 }));
        var other = Id(await PostAsync($"{Finances}/categories", new { name = "Fun", nature = "expense", displayOrder = 2 }));
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"{Finances}/budgets/{food}", new { month = "2026-01-01", amount = 200m })).StatusCode);
        await PostAsync($"{Finances}/transactions", new { accountId = account, kind = "expense", amount = 30m, occurredOn = "2026-02-06", description = "Bakery", userCategoryId = food });
        await PostAsync($"{Finances}/transactions", new { accountId = account, kind = "expense", amount = 40m, occurredOn = "2026-03-03", description = "Lunch", userCategoryId = food });

        var sources = await GetAsync($"{Goals}/sources");
        var budget = Assert.Single(sources["budgets"]!.AsArray())!;
        Assert.Equal((food, "BRL", 200m), (budget["categoryId"]!.GetValue<Guid>(), Str(budget, "currency"), Dec(budget, "amount")));
        Assert.Equal(["BRL"], sources["currencies"]!.AsArray().Select(c => c!.GetValue<string>()));

        var goal = await PostAsync(Goals, Budget(food));
        Assert.Equal(("budget", "BRL", "ok"), (Str(goal, "source"), Str(goal, "currency"), Str(goal, "sourceStatus")));
        var target = Assert.Single(goal["targets"]!.AsArray())!;
        Assert.Equal(("2026-01-01", 200m), (Str(target, "startsOn"), Dec(target, "target")));

        var entries = (await GetArrayAsync($"{Goals}/entries?from=2026-02-01&to=2026-03-31&goalId={Id(goal)}")).Select(e => e!).ToList();
        Assert.Equal([("2026-02-06", 30m), ("2026-03-03", 40m)], entries.Select(e => (Str(e, "occurredOn"), Dec(e, "value"))));
        Assert.All(entries, e => Assert.True(e["computed"]!.GetValue<bool>()));

        var log = await _client.PostAsJsonAsync($"{Goals}/{Id(goal)}/entries", new { occurredOn = "2026-03-03", value = 1 });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, log.StatusCode);

        // A category without a budget, or a budget goal that is not a monthly at-most sum, is refused.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.PostAsJsonAsync(Goals, Budget(other))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.PostAsJsonAsync(Goals, new
        {
            name = "Comida", kind = "quantity", shape = "recurring", rule = "at-least", period = "month", weekdays = 127, pace = true,
            display = "bar", target = 1, source = "budget", sourceRef = food, currency = "BRL",
        })).StatusCode);
    }

    [Fact]
    public async Task Contribution_and_balance_goals_follow_the_ledger()
    {
        await AuthAsync("goal-invest");
        var account = Id(await PostAsync($"{Finances}/accounts", new { name = "XP", type = "investment", currency = "BRL", displayOrder = 0, openingBalance = 10000 }));
        var classes = (await GetArrayAsync($"{Finances}/asset-classes")).Select(c => c!);
        var classId = classes.First(c => c["code"]?.GetValue<string>() == "stock")["id"]!.GetValue<Guid>();
        var asset = Id(await PostAsync($"{Finances}/assets", new { assetClassId = classId, name = "Itaúsa", code = "itsa4", currency = "BRL" }));
        await PostAsync($"{Finances}/positions", new { accountId = account, assetId = asset, kind = "buy", occurredOn = "2026-11-02", quantity = 100, unitPrice = 10, costs = 5 });

        var invest = await PostAsync(Goals, new
        {
            name = "Investir", kind = "quantity", shape = "recurring", rule = "at-least", period = "month", weekdays = 127, pace = false,
            display = "bar", target = 2000, source = "contributions", currency = "BRL",
        });
        var contributed = await GetArrayAsync($"{Goals}/entries?from=2026-11-01&to=2026-11-30&goalId={Id(invest)}");
        Assert.Equal([("2026-11-02", 1005m)], contributed.Select(e => (Str(e!, "occurredOn"), Dec(e!, "value"))));

        // The currency of a balance is the account's, whatever the request says.
        var reserve = await PostAsync(Goals, new
        {
            name = "Reserva", kind = "value", shape = "deadline", rule = "reach", weekdays = 127, pace = false, display = "bar",
            deadline = "2099-01-01", target = 20000, source = "balance", sourceRef = account, currency = "USD",
        });
        Assert.Equal("BRL", Str(reserve, "currency"));

        var today = DateOnly.Parse(Str(reserve, "startsOn"));
        var balances = (await GetArrayAsync($"{Goals}/entries?from={today.AddMonths(-3):yyyy-MM-dd}&to={today:yyyy-MM-dd}&goalId={Id(reserve)}")).Select(e => e!).ToList();
        Assert.True(balances.Count >= 2);
        // Today: 8 995 posted + 1 005 in the open position (INV-7).
        Assert.Equal((today.ToString("yyyy-MM-dd"), 10000m), (Str(balances[^1], "occurredOn"), Dec(balances[^1], "value")));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.PostAsJsonAsync(Goals, new
        {
            name = "Reserva", kind = "value", shape = "deadline", rule = "reach", weekdays = 127, pace = false, display = "bar",
            deadline = "2099-01-01", target = 20000, source = "balance", sourceRef = Guid.NewGuid(), currency = "BRL",
        })).StatusCode);
    }

    private static object Budget(Guid category) => new
    {
        name = "Comida", kind = "quantity", shape = "recurring", rule = "at-most", period = "month", weekdays = 127, pace = true,
        display = "bar", target = 1, source = "budget", sourceRef = category, currency = "BRL",
    };

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<JsonObject> PostAsync(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {(int)response.StatusCode} {json}");
        return json!["data"]!.AsObject();
    }

    private async Task<JsonObject> GetAsync(string url) => (await _client.GetFromJsonAsync<JsonObject>(url))!["data"]!.AsObject();

    private async Task<JsonArray> GetArrayAsync(string url) => (await _client.GetFromJsonAsync<JsonObject>(url))!["data"]!.AsArray();

    private static Guid Id(JsonNode node) => node["id"]!.GetValue<Guid>();
    private static string Str(JsonNode node, string field) => node[field]!.GetValue<string>();
    private static decimal Dec(JsonNode node, string field) => node[field]!.GetValue<decimal>();
}
