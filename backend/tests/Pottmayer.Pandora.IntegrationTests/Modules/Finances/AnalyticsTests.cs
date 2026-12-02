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
    private const string Tags = "/api/v1/finances/tags";
    private const string RecurringTransactions = "/api/v1/finances/recurring-transactions";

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

    [Fact]
    public async Task Top_expenses_and_tags_count_the_same_purchases_as_the_categories()
    {
        var ledger = await SeedAsync("analytics-top-tags");

        var top = await GetAsync<List<TopNode>>($"{Analytics}/top-expenses?from=2026-02-01&to=2026-02-28");
        Assert.Equal([120m, 30m], top.Select(t => t.Amount));
        Assert.Equal(ledger.Card, top[0].CardId);
        Assert.Single(await GetAsync<List<TopNode>>($"{Analytics}/top-expenses?from=2026-02-01&to=2026-02-28&limit=1"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.GetAsync($"{Analytics}/top-expenses?from=2026-02-01&to=2026-02-28&limit=0")).StatusCode);

        // Trip: the 120 purchase and the 30 one, less the 20 refund. Gift: only the refund, so nothing was spent on it.
        var trip = await PostIdAsync(Tags, new { name = "Trip" });
        var gift = await PostIdAsync(Tags, new { name = "Gift" });
        await LinkAsync(trip, ledger.Purchase);
        await LinkAsync(trip, ledger.Bakery);
        await LinkAsync(trip, ledger.Refund);
        await LinkAsync(gift, ledger.Refund);

        var tags = await GetAsync<List<TagNode>>($"{Analytics}/spending/tags?from=2026-02-01&to=2026-02-28");
        Assert.Equal(new TagNode(trip, 130m), Assert.Single(tags));
    }

    [Fact]
    public async Task Balances_statements_and_numbers_follow_the_accounts_and_the_card()
    {
        await AuthAsync("analytics-balances");
        var account = await PostIdAsync(Accounts, new { name = "Main", type = "checking", currency = "BRL", displayOrder = 0 });
        var card = await PostIdAsync(Cards, new { name = "Visa", closingDay = 25, dueDay = 5, currency = "BRL", accountId = account });
        await PostTxAsync(new { accountId = account, kind = "income", amount = 1000m, occurredOn = new DateOnly(2026, 1, 10), description = "Salary" });
        await PostTxAsync(new { accountId = account, kind = "expense", amount = 200m, occurredOn = new DateOnly(2026, 2, 5), description = "Rent" });
        await PostTxAsync(new { cardId = card, kind = "expense", amount = 300m, occurredOn = new DateOnly(2026, 2, 5), description = "TV" });

        var balances = await GetAsync<BalancesNode>($"{Analytics}/balances?until=2026-03-01&months=3");
        Assert.Equal(["2026-01", "2026-02", "2026-03"], balances.Months);
        Assert.Equal([1000m, 800m, 800m], Assert.Single(balances.Accounts).Balances);

        var statement = Assert.Single(await GetAsync<List<StatementNode>>($"{Analytics}/statements?until=2026-03-01&months=3"));
        Assert.Equal((card, 300m), (statement.CardId, statement.Amount));

        // Halfway through February: day 1 to 6 of February against day 1 to 6 of January.
        var halfway = await GetAsync<KpisNode>($"{Analytics}/kpis?month=2026-02-01&today=2026-02-06");
        Assert.Equal((800m, 500m, 0m, 0m), (halfway.NetWorth, halfway.Spent, halfway.SpentPrevious, halfway.Earned));
        Assert.Equal((card, 300m), (halfway.NextStatement!.CardId, halfway.NextStatement.Amount));

        var january = await GetAsync<KpisNode>($"{Analytics}/kpis?month=2026-01-01&today=2026-12-02");
        Assert.Equal((0m, 1000m), (january.Spent, january.Earned));
    }

    [Fact]
    public async Task Recurring_progress_expects_each_occurrence_and_counts_what_was_posted()
    {
        await AuthAsync("analytics-recurring");
        var account = await PostIdAsync(Accounts, new { name = "Main", type = "checking", currency = "BRL", displayOrder = 0 });
        var start = new DateOnly(2026, 6, 1);
        var gym = await PostIdAsync(RecurringTransactions, new
        {
            name = "Gym", accountId = account, kind = "expense", amount = 80m, amountIsEstimate = false, description = "Gym",
            frequency = "monthly", interval = 1, startDate = start, autoPost = false, autoGenerate = false
        });
        await PostIdAsync(RecurringTransactions, new
        {
            name = "Coffee", accountId = account, kind = "expense", amount = 10m, amountIsEstimate = false, description = "Coffee",
            frequency = "weekly", interval = 1, startDate = start, autoPost = false, autoGenerate = false
        });
        await PostIdAsync(RecurringTransactions, new
        {
            name = "Salary", accountId = account, kind = "income", amount = 5000m, amountIsEstimate = false, description = "Salary",
            frequency = "monthly", interval = 1, startDate = start, autoPost = false, autoGenerate = false
        });
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{RecurringTransactions}/{gym}/generate",
            new { destination = "transactions", occurredOn = new DateOnly(2026, 6, 5), amount = 95m })).StatusCode);

        // June: the gym came at 95 instead of 80; coffee on the 1st, 8th, 15th, 22nd and 29th. The salary is income.
        var june = await GetAsync<RecurringNode>($"{Analytics}/recurring?month=2026-06-01");
        Assert.Equal((145m, 95m), (june.Committed, june.Posted));
        Assert.Equal([("Gym", 80m, 95m), ("Coffee", 50m, 0m)], june.Items.Select(i => (i.Name, i.Expected, i.Posted)));

        var july = await GetAsync<RecurringNode>($"{Analytics}/recurring?month=2026-07-01");
        Assert.Equal((80m + 40m, 0m), (july.Committed, july.Posted));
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
        var bakery = await PostTxAsync(new { accountId = account, kind = "expense", amount = 30m, occurredOn = new DateOnly(2026, 2, 6), description = "Bakery", userCategoryId = food });
        var refund = await PostTxAsync(new { accountId = account, kind = "refund", amount = 20m, occurredOn = new DateOnly(2026, 2, 7), description = "Returned", userCategoryId = market });
        var voided = await PostTxAsync(new { accountId = account, kind = "expense", amount = 999m, occurredOn = new DateOnly(2026, 2, 8), description = "Mistake", userCategoryId = food });
        await PostTxAsync(new { accountId = dollars, kind = "expense", amount = 50m, occurredOn = new DateOnly(2026, 2, 9), description = "Abroad", userCategoryId = food });
        await PostTxAsync(new { accountId = account, kind = "expense", amount = 40m, occurredOn = new DateOnly(2026, 3, 3), description = "Lunch", userCategoryId = food });

        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{Transactions}/{voided.Id}/void", new { reason = "typo" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsync($"{Statements}/{purchase.CardStatementId}/close", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{Statements}/{purchase.CardStatementId}/pay", new { accountId = account, amount = 120m })).StatusCode);

        return new Ledger(card, food, market, purchase.Id, bakery.Id, refund.Id);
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

    private async Task LinkAsync(Guid tag, Guid transaction) =>
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{Tags}/{tag}/links", new { entityType = "transaction", entityId = transaction })).StatusCode);

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private sealed record Ledger(Guid Card, Guid Food, Guid Market, Guid Purchase, Guid Bakery, Guid Refund);
    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record TransactionNode(Guid Id, Guid? CardStatementId);
    private sealed record SliceNode(Guid? CategoryId, decimal Amount, bool HasChildren);
    private sealed record CashFlowNode(string Month, decimal Income, decimal Expense);
    private sealed record PaceNode(IReadOnlyList<decimal> Current, IReadOnlyList<decimal> Previous);
    private sealed record MonthNode(string Month, decimal Amount);
    private sealed record TrendNode(IReadOnlyList<MonthNode> Months, decimal Average);
    private sealed record ViewNode(string CardKey, string? View, bool? Collapsed);
    private sealed record TopNode(Guid Id, decimal Amount, Guid? CardId);
    private sealed record TagNode(Guid TagId, decimal Amount);
    private sealed record SeriesNode(Guid AccountId, IReadOnlyList<decimal> Balances);
    private sealed record BalancesNode(IReadOnlyList<string> Months, IReadOnlyList<SeriesNode> Accounts);
    private sealed record StatementNode(Guid CardId, decimal Amount);
    private sealed record NextStatementNode(Guid CardId, decimal Amount);
    private sealed record KpisNode(decimal NetWorth, decimal Spent, decimal SpentPrevious, decimal Earned, NextStatementNode? NextStatement);
    private sealed record ItemNode(string Name, decimal Expected, decimal Posted);
    private sealed record RecurringNode(decimal Committed, decimal Posted, IReadOnlyList<ItemNode> Items);
}
