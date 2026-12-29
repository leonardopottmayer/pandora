using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Finances;

/// <summary>
/// Collections: CRUD, transactions in and out (in bulk, from the transaction and when it is created), totals
/// counted like the charts, the filter on the transaction list, ownership, permissions, audit and the MCP tools.
/// </summary>
[Collection("Integration")]
public sealed class CollectionsTests : IAsyncLifetime
{
    private const string Accounts = "/api/v1/finances/accounts";
    private const string Cards = "/api/v1/finances/cards";
    private const string Categories = "/api/v1/finances/categories";
    private const string Transactions = "/api/v1/finances/transactions";
    private const string Collections = "/api/v1/finances/collections";
    private const string Tags = "/api/v1/finances/tags";
    private const string AuditUrl = "/api/v1/finances/audit";

    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CollectionsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Creates_renames_and_rejects_a_bad_or_repeated_name()
    {
        await AuthAsync("col-crud");
        var beach = await CreateCollectionAsync("Beach", "#0af");
        Assert.Equal(("Beach", "#0af", 0, 0), (beach.Name, beach.Color, beach.TransactionCount, beach.Totals.Count));

        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsJsonAsync(Collections, new { name = "beach" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync(Collections, new { name = "  " })).StatusCode);

        var renamed = await _client.PutAsJsonAsync($"{Collections}/{beach.Id}", new { name = "Beach 26/27" });
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        var only = Assert.Single(await GetAsync<List<CollectionNode>>(Collections));
        Assert.Equal((beach.Id, "Beach 26/27", null), (only.Id, only.Name, only.Color));
    }

    [Fact]
    public async Task Totals_count_like_the_charts_and_split_by_currency_and_top_level_category()
    {
        await AuthAsync("col-totals");
        var account = await CreateAccountAsync("Wallet", "BRL");
        var other = await CreateAccountAsync("Savings", "BRL");
        var dollars = await CreateAccountAsync("Dollars", "USD");
        var food = await CreateCategoryAsync("Food", null);
        var market = await CreateCategoryAsync("Market", food);
        var collection = await CreateCollectionAsync("Trip");

        var lunch = await CreateTxAsync(new { accountId = account, kind = "expense", amount = 30m, occurredOn = Today.AddYears(-1), description = "Lunch", userCategoryId = food });
        var groceries = await CreateTxAsync(new { accountId = account, kind = "expense", amount = 100m, occurredOn = Today, description = "Market", userCategoryId = market });
        var share = await CreateTxAsync(new { accountId = account, kind = "income", amount = 50m, occurredOn = Today, description = "Friend's share" });
        var dinner = await CreateTxAsync(new { accountId = dollars, kind = "expense", amount = 20m, occurredOn = Today, description = "Dinner" });
        var voided = await CreateTxAsync(new { accountId = account, kind = "expense", amount = 999m, occurredOn = Today, description = "Mistake" });
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{Transactions}/{voided}/void", new { })).StatusCode);
        var transfer = await _client.PostAsJsonAsync($"{Transactions}/transfer", new
        {
            fromAccountId = account, toAccountId = other, amountOut = 500m, occurredOn = Today, description = "Move",
        });
        Assert.Equal(HttpStatusCode.OK, transfer.StatusCode);
        var legs = (await GetAsync<List<TxNode>>($"{Transactions}?text=Move")).Select(t => t.Id).ToArray();
        Assert.Equal(2, legs.Length);

        await AddAsync(collection.Id, [lunch, groceries, share, dinner, voided, .. legs]);

        var result = await GetAsync<CollectionNode>($"{Collections}/{collection.Id}");
        Assert.Equal(7, result.TransactionCount);
        Assert.Equal(["BRL", "USD"], result.Totals.Select(t => t.Currency));
        var brl = result.Totals[0];
        Assert.Equal((130m, 50m, -80m), (brl.Spent, brl.Earned, brl.Balance));
        var slice = Assert.Single(brl.Categories);
        Assert.Equal((food, 130m, true), (slice.CategoryId!.Value, slice.Amount, slice.HasChildren));
        Assert.Equal((20m, 0m, -20m), (result.Totals[1].Spent, result.Totals[1].Earned, result.Totals[1].Balance));

        var listed = Assert.Single(await GetAsync<List<CollectionNode>>(Collections));
        Assert.Equal((7, 130m), (listed.TransactionCount, listed.Totals[0].Spent));
    }

    [Fact]
    public async Task Adding_twice_adds_once_and_removing_takes_only_the_link()
    {
        await AuthAsync("col-links");
        var account = await CreateAccountAsync("Wallet", "BRL");
        var a = await CreateExpenseAsync(account, "A");
        var b = await CreateExpenseAsync(account, "B");
        var beach = await CreateCollectionAsync("Beach");
        var family = await CreateCollectionAsync("Family");

        Assert.Equal(1, await AddAsync(beach.Id, [a, a]));
        Assert.Equal(1, await AddAsync(beach.Id, [a, b]));
        Assert.Equal(1, await AddAsync(family.Id, [a]));
        Assert.Equal(new[] { beach.Id, family.Id }.Order(), (await GetAsync<List<Guid>>($"{Transactions}/{a}/collections")).Order());

        var removed = await _client.PostAsJsonAsync($"{Collections}/{beach.Id}/transactions/remove", new { transactionIds = new[] { a, Guid.NewGuid() } });
        Assert.Equal(1, (await removed.Content.ReadFromJsonAsync<Envelope<int>>())!.Data);
        Assert.Equal(["B"], (await GetAsync<List<TxNode>>($"{Transactions}?collections={beach.Id}")).Select(t => t.Description));
        Assert.Equal([family.Id], await GetAsync<List<Guid>>($"{Transactions}/{a}/collections"));
        Assert.Equal(2, (await GetAsync<List<TxNode>>(Transactions)).Count);
    }

    [Fact]
    public async Task The_list_filters_by_any_of_the_collections_and_by_tags_together()
    {
        await AuthAsync("col-filter");
        var account = await CreateAccountAsync("Wallet", "BRL");
        var a = await CreateExpenseAsync(account, "A");
        var b = await CreateExpenseAsync(account, "B");
        var c = await CreateExpenseAsync(account, "C");
        var one = await CreateCollectionAsync("One");
        var two = await CreateCollectionAsync("Two");
        await AddAsync(one.Id, [a]);
        await AddAsync(two.Id, [b]);
        var tagResponse = await _client.PostAsJsonAsync(Tags, new { name = "Fuel" });
        var tag = (await tagResponse.Content.ReadFromJsonAsync<Envelope<IdNode>>())!.Data.Id;
        foreach (var tx in new[] { a, c })
            Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"{Transactions}/{tx}/tags", new { tagIds = new[] { tag } })).StatusCode);

        async Task<IEnumerable<string>> Names(string query) =>
            (await GetAsync<List<TxNode>>($"{Transactions}?{query}")).Select(t => t.Description).Order();

        Assert.Equal(["A", "B"], await Names($"collections={one.Id}&collections={two.Id}"));
        Assert.Equal(["A"], await Names($"collections={one.Id}&collections={two.Id}&tags={tag}"));
        Assert.Empty(await Names($"collections={two.Id}&tags={tag}"));
    }

    [Fact]
    public async Task Setting_a_transactions_collections_replaces_the_set()
    {
        await AuthAsync("col-set");
        var tx = await CreateExpenseAsync(await CreateAccountAsync("Wallet", "BRL"), "A");
        var a = await CreateCollectionAsync("A");
        var b = await CreateCollectionAsync("B");
        var c = await CreateCollectionAsync("C");

        await _client.PutAsJsonAsync($"{Transactions}/{tx}/collections", new { collectionIds = new[] { a.Id, b.Id } });
        var response = await _client.PutAsJsonAsync($"{Transactions}/{tx}/collections", new { collectionIds = new[] { b.Id, c.Id } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new[] { b.Id, c.Id }.Order(), (await GetAsync<List<Guid>>($"{Transactions}/{tx}/collections")).Order());
    }

    [Fact]
    public async Task A_new_transaction_and_every_installment_go_into_the_chosen_collections()
    {
        await AuthAsync("col-create");
        var account = await CreateAccountAsync("Checking", "BRL");
        var cardResponse = await _client.PostAsJsonAsync(Cards,
            new { name = "Card", closingDay = 10, dueDay = 20, currency = "BRL", creditLimit = 5000m, accountId = account });
        Assert.Equal(HttpStatusCode.OK, cardResponse.StatusCode);
        var card = (await cardResponse.Content.ReadFromJsonAsync<Envelope<IdNode>>())!.Data.Id;
        var beach = await CreateCollectionAsync("Beach");
        Guid[] into = [beach.Id];

        await CreateTxAsync(new { accountId = account, kind = "expense", amount = 10m, occurredOn = Today, description = "Pix", collectionIds = into });
        await CreateTxAsync(new { cardId = card, kind = "expense", amount = 20m, occurredOn = Today, description = "Card", collectionIds = into });
        await CreateTxAsync(new { cardId = card, kind = "expense", amount = 300m, occurredOn = Today, description = "House", installments = 3, collectionIds = into });

        var result = await GetAsync<CollectionNode>($"{Collections}/{beach.Id}");
        Assert.Equal((5, 330m), (result.TransactionCount, Assert.Single(result.Totals).Spent));

        // An unknown collection writes nothing.
        var refused = await _client.PostAsJsonAsync(Transactions, new
        {
            accountId = account, kind = "expense", amount = 1m, occurredOn = Today, description = "Refused", collectionIds = new[] { beach.Id, Guid.NewGuid() },
        });
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        Assert.Empty(await GetAsync<List<TxNode>>($"{Transactions}?text=Refused"));
    }

    [Fact]
    public async Task Another_users_collections_and_transactions_are_404()
    {
        await AuthAsync("col-owner");
        var theirTx = await CreateExpenseAsync(await CreateAccountAsync("Wallet", "BRL"), "Theirs");
        var theirs = await CreateCollectionAsync("Theirs");
        await AddAsync(theirs.Id, [theirTx]);

        await AuthAsync("col-stranger");
        var mine = await CreateCollectionAsync("Mine");
        var myTx = await CreateExpenseAsync(await CreateAccountAsync("Wallet", "BRL"), "Mine");

        HttpResponseMessage[] refused =
        [
            await _client.GetAsync($"{Collections}/{theirs.Id}"),
            await _client.PutAsJsonAsync($"{Collections}/{theirs.Id}", new { name = "Stolen" }),
            await _client.DeleteAsync($"{Collections}/{theirs.Id}"),
            await _client.PostAsJsonAsync($"{Collections}/{theirs.Id}/transactions", new { transactionIds = new[] { myTx } }),
            await _client.PostAsJsonAsync($"{Collections}/{theirs.Id}/transactions/remove", new { transactionIds = new[] { theirTx } }),
            await _client.PostAsJsonAsync($"{Collections}/{mine.Id}/transactions", new { transactionIds = new[] { myTx, theirTx } }),
            await _client.GetAsync($"{Transactions}/{theirTx}/collections"),
            await _client.PutAsJsonAsync($"{Transactions}/{myTx}/collections", new { collectionIds = new[] { theirs.Id } }),
        ];

        Assert.All(refused, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(0, (await GetAsync<CollectionNode>($"{Collections}/{mine.Id}")).TransactionCount);
        Assert.Empty(await GetAsync<List<TxNode>>($"{Transactions}?collections={theirs.Id}"));
    }

    [Fact]
    public async Task Deleting_a_collection_keeps_its_transactions_and_the_audit_keeps_the_links()
    {
        await AuthAsync("col-delete");
        var tx = await CreateExpenseAsync(await CreateAccountAsync("Wallet", "BRL"), "Kept");
        var doomed = await CreateCollectionAsync("Doomed");
        await AddAsync(doomed.Id, [tx]);

        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Collections}/{doomed.Id}")).StatusCode);

        Assert.Empty(await GetAsync<List<CollectionNode>>(Collections));
        Assert.Equal("Kept", Assert.Single(await GetAsync<List<TxNode>>(Transactions)).Description);
        var events = (await GetAsync<List<AuditNode>>($"{AuditUrl}?entityType=collection&entityId={doomed.Id}")).Select(e => e.EventType).ToList();
        Assert.Equal(["collection.created", "collection.deleted", "collection.transactions-added"], events.Order());
    }

    [Fact]
    public async Task Creating_a_transaction_into_a_collection_needs_the_assign_permission()
    {
        await AuthAsync("col-denied");
        var account = await CreateAccountAsync("Wallet", "BRL");
        var beach = await CreateCollectionAsync("Beach");
        var userId = (await GetAsync<IdNode>("/api/v1/identity/me")).Id;
        await using (var connection = new NpgsqlConnection(_factory.ConnectionString))
        {
            await connection.OpenAsync();
            await using var deny = new NpgsqlCommand(
                "INSERT INTO admin.adm005_user_permission (user_id, pattern, effect) VALUES ($1, 'finances.collections.assign', 'deny')", connection);
            deny.Parameters.AddWithValue(userId);
            await deny.ExecuteNonQueryAsync();
        }
        await _factory.Services.GetRequiredService<IPermissionChecker>().InvalidateAsync(userId.ToString());

        var refused = await _client.PostAsJsonAsync(Transactions, new
        {
            accountId = account, kind = "expense", amount = 1m, occurredOn = Today, description = "X", collectionIds = new[] { beach.Id },
        });

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Empty(await GetAsync<List<TxNode>>(Transactions));
        await CreateExpenseAsync(account, "Without a collection");
    }

    [Fact]
    public async Task An_agent_keeps_a_collection_through_the_mcp_tools()
    {
        await AuthAsync("col-agent");
        var account = await CreateAccountAsync("Wallet", "BRL");
        await using var agent = await ConnectAsync();

        var id = Structured(await CallAsync(agent, "finances_create_collection", new() { ["name"] = "Beach" })).GetProperty("id").GetGuid();
        await CallAsync(agent, "finances_create_transaction", new()
        {
            ["kind"] = "expense", ["amount"] = 40m, ["occurredOn"] = Today.ToString("yyyy-MM-dd"), ["description"] = "Ice",
            ["accountId"] = account, ["collectionIds"] = new[] { id },
        });
        var fuel = await CreateExpenseAsync(account, "Fuel");
        await CallAsync(agent, "finances_add_collection_transactions", new() { ["id"] = id, ["transactionIds"] = new[] { fuel } });
        Assert.Equal(2, Structured(await CallAsync(agent, "finances_get_collection", new() { ["id"] = id })).GetProperty("transactionCount").GetInt32());

        await CallAsync(agent, "finances_update_collection", new() { ["id"] = id, ["name"] = "Beach 26/27" });
        await CallAsync(agent, "finances_remove_collection_transactions", new() { ["id"] = id, ["transactionIds"] = new[] { fuel } });
        var left = Assert.Single(await GetAsync<List<CollectionNode>>(Collections));
        Assert.Equal(("Beach 26/27", 1), (left.Name, left.TransactionCount));

        await CallAsync(agent, "finances_set_transaction_collections", new() { ["transactionId"] = fuel, ["collectionIds"] = new[] { id } });
        Assert.Contains(id.ToString(), Text(await CallAsync(agent, "finances_get_transaction_collections", new() { ["transactionId"] = fuel })));
        Assert.Contains("Beach 26/27", Text(await CallAsync(agent, "finances_list_collections", new())));
        var listed = Text(await CallAsync(agent, "finances_list_transactions", new() { ["collections"] = new[] { id } }));
        Assert.Contains("Ice", listed);
        Assert.Contains("Fuel", listed);

        await CallAsync(agent, "finances_delete_collection", new() { ["id"] = id });
        Assert.Empty(await GetAsync<List<CollectionNode>>(Collections));
    }

    // ── helpers ──

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private Task<CollectionNode> CreateCollectionAsync(string name, string? color = null) =>
        PostAsync<CollectionNode>(Collections, new { name, color });

    private Task<int> AddAsync(Guid collectionId, Guid[] transactionIds) =>
        PostAsync<int>($"{Collections}/{collectionId}/transactions", new { transactionIds });

    private async Task<Guid> CreateAccountAsync(string name, string currency) =>
        (await PostAsync<IdNode>(Accounts, new { name, type = "checking", currency, displayOrder = 0 })).Id;

    private async Task<Guid> CreateCategoryAsync(string name, Guid? parentCategoryId) =>
        (await PostAsync<IdNode>(Categories, new { name, nature = "expense", parentCategoryId, displayOrder = 0 })).Id;

    private async Task<Guid> CreateTxAsync(object body) => (await PostAsync<IdNode>(Transactions, body)).Id;

    private Task<Guid> CreateExpenseAsync(Guid accountId, string description) =>
        CreateTxAsync(new { accountId, kind = "expense", amount = 10m, occurredOn = Today, description });

    private async Task<McpClient> ConnectAsync()
    {
        var key = (await PostAsync<JsonElement>("/api/v1/identity/api-keys",
            new { name = "Agent", kind = "agent", access = "full", permissions = Array.Empty<string>() })).GetProperty("secret").GetString()!;
        var http = _factory.CreateClient();
        return await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress!, "/api/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["X-Api-Key"] = key },
        }, http));
    }

    private static async Task<CallToolResult> CallAsync(McpClient client, string tool, Dictionary<string, object?> args)
    {
        var result = await client.CallToolAsync(tool, args);
        Assert.False(result.IsError == true, Text(result));
        return result;
    }

    private static JsonElement Structured(CallToolResult result) => result.StructuredContent!.Value;

    private static string Text(CallToolResult result) => string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record TxNode(Guid Id, string Description);
    private sealed record AuditNode(string EventType);
    private sealed record SliceNode(Guid? CategoryId, decimal Amount, bool HasChildren);
    private sealed record TotalNode(string Currency, decimal Spent, decimal Earned, decimal Balance, IReadOnlyList<SliceNode> Categories);
    private sealed record CollectionNode(Guid Id, string Name, string? Color, int TransactionCount, IReadOnlyList<TotalNode> Totals);
}
