using System.Net;
using System.Net.Http.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Finances;

/// <summary>
/// The sums behind the chart cards: what counts as spending (a card purchase once, refunds taking away,
/// no payments, no voided entries, one currency), subcategories rolling into their parent, and the saved views.
/// </summary>
[Collection("Integration")]
public sealed class AnalyticsTests : IAsyncLifetime
{
    private const string Accounts = "/api/v1/finances/accounts";
    private const string Cards = "/api/v1/finances/cards";
    private const string Categories = "/api/v1/finances/categories";
    private const string Transactions = "/api/v1/finances/transactions";
    private const string Statements = "/api/v1/finances/statements";
    private const string Analytics = "/api/v1/finances/analytics";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AnalyticsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Spending_counts_a_card_purchase_once_and_rolls_subcategories_into_their_parent()
    {
        var ledger = await SeedAsync("analytics-spending");

        var roots = await GetAsync<List<SliceNode>>($"{Analytics}/spending?from=2026-02-01&to=2026-02-28");

        // 120 on the card + 30 from the account − 20 refunded; the statement payment and the voided entry add nothing.
        var food = Assert.Single(roots);
        Assert.Equal(ledger.Food, food.CategoryId);
        Assert.Equal(130m, food.Amount);
        Assert.True(food.HasChildren);

        var opened = await GetAsync<List<SliceNode>>($"{Analytics}/spending?from=2026-02-01&to=2026-02-28&parentId={ledger.Food}");
        Assert.Equal([(ledger.Market, 100m), (ledger.Food, 30m)], opened.Select(s => (s.CategoryId!.Value, s.Amount)));

        var onCard = await GetAsync<List<SliceNode>>($"{Analytics}/spending?from=2026-02-01&to=2026-02-28&cardIds={ledger.Card}");
        Assert.Equal(120m, Assert.Single(onCard).Amount);

        var inDollars = await GetAsync<List<SliceNode>>($"{Analytics}/spending?from=2026-02-01&to=2026-02-28&currency=USD");
        Assert.Equal(50m, Assert.Single(inDollars).Amount);
    }

    [Fact]
    public async Task Cash_flow_pace_and_trend_split_the_same_ledger_by_month_and_day()
    {
        var ledger = await SeedAsync("analytics-months");

        var flow = await GetAsync<List<CashFlowNode>>($"{Analytics}/cash-flow?until=2026-03-01&months=3");
        Assert.Equal(["2026-01", "2026-02", "2026-03"], flow.Select(m => m.Month));
        Assert.Equal((0m, 0m), (flow[0].Income, flow[0].Expense));
        Assert.Equal((500m, 130m), (flow[1].Income, flow[1].Expense));
        Assert.Equal((0m, 40m), (flow[2].Income, flow[2].Expense));

        var pace = await GetAsync<PaceNode>($"{Analytics}/spending/pace?month=2026-03-01");
        Assert.Equal(31, pace.Current.Count);
        Assert.Equal(28, pace.Previous.Count);
        Assert.Equal(0m, pace.Current[1]);
        Assert.Equal(40m, pace.Current[2]);
        Assert.Equal(130m, pace.Previous[^1]);

        var trend = await GetAsync<TrendNode>($"{Analytics}/spending/monthly?categoryId={ledger.Food}&until=2026-03-01&months=3");
        Assert.Equal([0m, 130m, 40m], trend.Months.Select(m => m.Amount));
        Assert.Equal(56.67m, trend.Average);
    }

    [Fact]
    public async Task A_period_that_ends_before_it_starts_is_rejected()
    {
        await AuthAsync("analytics-period");

        var response = await _client.GetAsync($"{Analytics}/spending?from=2026-03-01&to=2026-02-01");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task A_chart_view_is_saved_per_card_and_keeps_what_was_not_sent()
    {
        await AuthAsync("analytics-views");

        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"{Analytics}/views/spending-by-category", new { view = "bar" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"{Analytics}/views/spending-by-category", new { collapsed = true })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.PutAsJsonAsync($"{Analytics}/views/Not A Key", new { view = "bar" })).StatusCode);

        var views = await GetAsync<List<ViewNode>>($"{Analytics}/views");
        Assert.Equal(new ViewNode("spending-by-category", "bar", true), Assert.Single(views));
    }

    /// <summary>
    /// February: 500 of income, 120 on the card in Market (paid from the account), 30 from the account in Food,
    /// 20 refunded in Market, 999 in Food voided, 50 in Food from a dollar account. March: 40 in Food on day 3.
    /// </summary>
    private async Task<Ledger> SeedAsync(string username)
    {
        await AuthAsync(username);
        var account = await PostIdAsync(Accounts, new { name = "Checking", type = "checking", currency = "BRL", displayOrder = 0, openingBalance = 1000m });
        var dollars = await PostIdAsync(Accounts, new { name = "Dollars", type = "international", currency = "USD", displayOrder = 1 });
        var card = await PostIdAsync(Cards, new { name = "Visa", closingDay = 10, dueDay = 20, currency = "BRL", accountId = account });
        var food = await PostIdAsync(Categories, new { name = "Food", nature = "expense", displayOrder = 1 });
        var market = await PostIdAsync(Categories, new { name = "Market", nature = "expense", parentCategoryId = food, displayOrder = 1 });

        await PostTxAsync(new { accountId = account, kind = "income", amount = 500m, occurredOn = new DateOnly(2026, 2, 1), description = "Salary" });
        var purchase = await PostTxAsync(new { cardId = card, kind = "expense", amount = 120m, occurredOn = new DateOnly(2026, 2, 5), description = "Market", userCategoryId = market });
        await PostTxAsync(new { accountId = account, kind = "expense", amount = 30m, occurredOn = new DateOnly(2026, 2, 6), description = "Bakery", userCategoryId = food });
        await PostTxAsync(new { accountId = account, kind = "refund", amount = 20m, occurredOn = new DateOnly(2026, 2, 7), description = "Returned", userCategoryId = market });
        var voided = await PostTxAsync(new { accountId = account, kind = "expense", amount = 999m, occurredOn = new DateOnly(2026, 2, 8), description = "Mistake", userCategoryId = food });
        await PostTxAsync(new { accountId = dollars, kind = "expense", amount = 50m, occurredOn = new DateOnly(2026, 2, 9), description = "Abroad", userCategoryId = food });
        await PostTxAsync(new { accountId = account, kind = "expense", amount = 40m, occurredOn = new DateOnly(2026, 3, 3), description = "Lunch", userCategoryId = food });

        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{Transactions}/{voided.Id}/void", new { reason = "typo" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsync($"{Statements}/{purchase.CardStatementId}/close", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{Statements}/{purchase.CardStatementId}/pay", new { accountId = account, amount = 120m })).StatusCode);

        return new Ledger(card, food, market);
    }

    private async Task<T> GetAsync<T>(string url)
    {
        var response = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<Guid> PostIdAsync(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<IdNode>>())!.Data.Id;
    }

    private async Task<TransactionNode> PostTxAsync(object body)
    {
        var response = await _client.PostAsJsonAsync(Transactions, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<TransactionNode>>())!.Data;
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private sealed record Ledger(Guid Card, Guid Food, Guid Market);
    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record TransactionNode(Guid Id, Guid? CardStatementId);
    private sealed record SliceNode(Guid? CategoryId, decimal Amount, bool HasChildren);
    private sealed record CashFlowNode(string Month, decimal Income, decimal Expense);
    private sealed record PaceNode(IReadOnlyList<decimal> Current, IReadOnlyList<decimal> Previous);
    private sealed record MonthNode(string Month, decimal Amount);
    private sealed record TrendNode(IReadOnlyList<MonthNode> Months, decimal Average);
    private sealed record ViewNode(string CardKey, string? View, bool? Collapsed);
}
