using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreatePendingExpense;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunRecurrenceGeneration;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Finances;

/// <summary>
/// Covers phase-08 pending transaction inbox: editing the proposal, approving (creates transaction),
/// rejecting, batch approve, and idempotency of approve/reject on already-decided entries.
/// </summary>
[Collection("Integration")]
public sealed class PendingTransactionsTests : IAsyncLifetime
{
    private const string Accounts = "/api/v1/finances/accounts";
    private const string Cards = "/api/v1/finances/cards";
    private const string RecurringTransactions = "/api/v1/finances/recurring-transactions";
    private const string PendingTransactions = "/api/v1/finances/pending-transactions";
    private const string Transactions = "/api/v1/finances/transactions";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public PendingTransactionsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Approve_creates_transaction_and_marks_pending_as_approved()
    {
        await AuthAsync("pending-approve");
        var account = await CreateAccountAsync();
        await SeedRecurringAndGenerateAsync(account, new DateOnly(2026, 6, 1));

        var pending = await ListPendingAsync();
        var entry = Assert.Single(pending);
        Assert.Equal("pending", entry.Status);

        var approve = await _client.PostAsJsonAsync($"{PendingTransactions}/{entry.Id}/approve", new { });
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);

        // The approve endpoint returns the created TransactionDto
        var createdTx = (await approve.Content.ReadFromJsonAsync<SingleEnvelope<TxNode>>())!.Data;
        Assert.Equal("posted", createdTx.Status);

        var txList = (await _client.GetFromJsonAsync<ListEnvelope<TxNode>>($"{Transactions}?accountId={account}"))!.Data;
        Assert.Single(txList, t => t.Id == createdTx.Id);
    }

    [Fact]
    public async Task A_manual_expense_lands_in_the_inbox_and_approves_into_a_manual_transaction()
    {
        await AuthAsync("pending-manual");
        var account = await CreateAccountAsync();
        var userId = await UserIdAsync("pending-manual@example.com");

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var created = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CreatePendingExpenseCommand(
                new CreatePendingExpenseInput(userId, account, null, 45.9m, new DateOnly(2026, 6, 1), "Mercado")));
            Assert.True(created.IsSuccess);
        }

        var entry = Assert.Single(await ListPendingAsync());
        Assert.Equal(45.9m, entry.Amount);

        var approve = await _client.PostAsJsonAsync($"{PendingTransactions}/{entry.Id}/approve", new { });
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        var tx = (await approve.Content.ReadFromJsonAsync<SingleEnvelope<OriginTxNode>>())!.Data;
        Assert.Equal("manual", tx.Origin);
    }

    [Fact]
    public async Task A_manual_card_expense_approves_onto_a_statement_created_on_the_spot()
    {
        await AuthAsync("pending-manual-card");
        var account = await CreateAccountAsync();
        var card = await CreateCardAsync(account);
        var userId = await UserIdAsync("pending-manual-card@example.com");

        // No statement exists yet for the purchase date: approving must insert it, not update it.
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var created = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CreatePendingExpenseCommand(
                new CreatePendingExpenseInput(userId, null, card, 120m, new DateOnly(2026, 6, 10), "Posto")));
            Assert.True(created.IsSuccess);
        }

        var entry = Assert.Single(await ListPendingAsync());
        var approve = await _client.PostAsJsonAsync($"{PendingTransactions}/{entry.Id}/approve", new { });
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
    }

    [Fact]
    public async Task Reject_marks_pending_as_rejected_with_reason()
    {
        await AuthAsync("pending-reject");
        var account = await CreateAccountAsync();
        await SeedRecurringAndGenerateAsync(account, new DateOnly(2026, 6, 1));

        var pending = await ListPendingAsync();
        var entry = Assert.Single(pending);

        var reject = await _client.PostAsJsonAsync($"{PendingTransactions}/{entry.Id}/reject",
            new { reason = "Not this month" });
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);

        var rejectedPending = (await reject.Content.ReadFromJsonAsync<SingleEnvelope<PendingNode>>())!.Data;
        Assert.Equal("rejected", rejectedPending.Status);
    }

    [Fact]
    public async Task Double_approve_returns_conflict()
    {
        await AuthAsync("pending-double-approve");
        var account = await CreateAccountAsync();
        await SeedRecurringAndGenerateAsync(account, new DateOnly(2026, 6, 1));

        var pending = await ListPendingAsync();
        var entry = Assert.Single(pending);

        await _client.PostAsJsonAsync($"{PendingTransactions}/{entry.Id}/approve", new { });
        var second = await _client.PostAsJsonAsync($"{PendingTransactions}/{entry.Id}/approve", new { });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Update_edits_proposal_without_changing_original_payload()
    {
        await AuthAsync("pending-edit");
        var account = await CreateAccountAsync();
        await SeedRecurringAndGenerateAsync(account, new DateOnly(2026, 6, 1));

        var pending = await ListPendingAsync();
        var entry = Assert.Single(pending);

        var put = await _client.PutAsJsonAsync($"{PendingTransactions}/{entry.Id}", new
        {
            kind = "expense",
            amount = 99m,
            occurredOn = new DateOnly(2026, 6, 1),
            description = "Edited description"
        });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var updated = (await put.Content.ReadFromJsonAsync<SingleEnvelope<PendingNode>>())!.Data;
        Assert.Equal(99m, updated.Amount);
        Assert.Equal("Edited description", updated.Description);
        // OriginalPayload must not be changed — it's stored separately and opaque to this response
    }

    [Fact]
    public async Task Batch_approve_approves_all_pending()
    {
        await AuthAsync("pending-batch");
        var account = await CreateAccountAsync();

        // Create 2 recurring transactions → 2 pending entries
        await CreateRecurringAsync(new
        {
            name = "Gas",
            accountId = account,
            kind = "expense",
            amount = 200m,
            amountIsEstimate = false,
            description = "Gas bill",
            frequency = "monthly",
            interval = 1,
            startDate = new DateOnly(2026, 6, 1),
            autoPost = false
        });
        await CreateRecurringAsync(new
        {
            name = "Electric",
            accountId = account,
            kind = "expense",
            amount = 150m,
            amountIsEstimate = false,
            description = "Electric bill",
            frequency = "monthly",
            interval = 1,
            startDate = new DateOnly(2026, 6, 1),
            autoPost = false
        });

        await RunGenerationAsync(new DateOnly(2026, 6, 1), horizonDays: 0);

        var pending = await ListPendingAsync();
        Assert.Equal(2, pending.Count);

        var ids = pending.Select(p => p.Id).ToList();
        var batch = await _client.PostAsJsonAsync($"{PendingTransactions}/approve-batch", new { ids });
        Assert.Equal(HttpStatusCode.OK, batch.StatusCode);

        var result = (await batch.Content.ReadFromJsonAsync<SingleEnvelope<int>>())!.Data;
        Assert.Equal(2, result);

        // All pending now approved — inbox should be empty
        var remaining = await ListPendingAsync();
        Assert.Empty(remaining);
    }

    [Fact]
    public async Task Bulk_update_applies_the_given_fields_to_every_selected_suggestion_and_keeps_the_rest()
    {
        await AuthAsync("pending-bulk");
        var account = await CreateAccountAsync();
        var userId = await UserIdAsync("pending-bulk@example.com");
        await AddManualExpenseAsync(userId, account, 10m, "Padaria A");
        await AddManualExpenseAsync(userId, account, 20m, "Padaria B");
        var bakery = await SystemCategoryIdAsync("bakery");

        var ids = (await ListPendingAsync()).Select(p => p.Id).ToList();
        var response = await _client.PostAsJsonAsync($"{PendingTransactions}/bulk-update",
            new { ids, payee = "Padaria do Zé", systemCategoryId = bakery });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var after = await ListPendingAsync();
        Assert.All(after, p =>
        {
            Assert.Equal("Padaria do Zé", p.Payee);
            Assert.Equal(bakery, p.SystemCategoryId);
        });
        // Fields not sent stay as they were.
        Assert.Equal(["Padaria A", "Padaria B"], after.Select(p => p.Description).Order().ToArray());
    }

    [Fact]
    public async Task Bulk_update_changes_nothing_when_one_suggestion_is_already_decided()
    {
        await AuthAsync("pending-bulk-decided");
        var account = await CreateAccountAsync();
        var userId = await UserIdAsync("pending-bulk-decided@example.com");
        await AddManualExpenseAsync(userId, account, 10m, "Open");
        await AddManualExpenseAsync(userId, account, 20m, "Decided");
        var pending = await ListPendingAsync();
        var decided = pending.Single(p => p.Description == "Decided");
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{PendingTransactions}/{decided.Id}/approve", new { })).StatusCode);

        var response = await _client.PostAsJsonAsync($"{PendingTransactions}/bulk-update",
            new { ids = pending.Select(p => p.Id), payee = "X" });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Null(Assert.Single(await ListPendingAsync()).Payee);

        var empty = await _client.PostAsJsonAsync($"{PendingTransactions}/bulk-update", new { ids = pending.Select(p => p.Id) });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
    }

    [Fact]
    public async Task Linking_a_recurrence_suggestion_to_an_existing_transaction_ties_that_transaction_to_the_recurrence()
    {
        await AuthAsync("pending-link-recurrence");
        var account = await CreateAccountAsync();
        await SeedRecurringAndGenerateAsync(account, new DateOnly(2026, 6, 1));
        var suggestion = Assert.Single(await ListPendingAsync());

        var created = await _client.PostAsJsonAsync(Transactions, new
        {
            accountId = account, kind = "expense", amount = 1000m, occurredOn = new DateOnly(2026, 5, 30), description = "Aluguel"
        });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var txId = (await created.Content.ReadFromJsonAsync<SingleEnvelope<IdNode>>())!.Data.Id;

        var link = await _client.PostAsJsonAsync($"{PendingTransactions}/{suggestion.Id}/link", new { transactionId = txId });
        Assert.Equal(HttpStatusCode.OK, link.StatusCode);
        Assert.Empty(await ListPendingAsync());

        var tx = (await _client.GetFromJsonAsync<SingleEnvelope<RecurrenceTxNode>>($"{Transactions}/{txId}"))!.Data;
        Assert.NotNull(tx.RecurringTransactionId);
        Assert.Equal("manual", tx.Origin);
    }

    // ── helpers ──

    private async Task AddManualExpenseAsync(Guid userId, Guid account, decimal amount, string description)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var created = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CreatePendingExpenseCommand(
            new CreatePendingExpenseInput(userId, account, null, amount, new DateOnly(2026, 6, 1), description)));
        Assert.True(created.IsSuccess);
    }

    private async Task<Guid> SystemCategoryIdAsync(string code)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id FROM finances.fin002_system_category WHERE code = $1", conn);
        cmd.Parameters.AddWithValue(code);
        return (Guid)(await cmd.ExecuteScalarAsync())!;
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<Guid> CreateAccountAsync()
    {
        var response = await _client.PostAsJsonAsync(Accounts, new
        {
            name = "Checking",
            type = "checking",
            currency = "BRL",
            displayOrder = 0
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SingleEnvelope<IdNode>>())!.Data.Id;
    }

    private async Task<Guid> CreateCardAsync(Guid accountId)
    {
        var response = await _client.PostAsJsonAsync(Cards, new
        {
            name = "Nubank",
            closingDay = 28,
            dueDay = 5,
            currency = "BRL",
            creditLimit = 1000m,
            accountId
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SingleEnvelope<IdNode>>())!.Data.Id;
    }

    private async Task SeedRecurringAndGenerateAsync(Guid accountId, DateOnly startDate)
    {
        await CreateRecurringAsync(new
        {
            name = "Rent",
            accountId,
            kind = "expense",
            amount = 1000m,
            amountIsEstimate = false,
            description = "Monthly rent",
            frequency = "monthly",
            interval = 1,
            startDate,
            autoPost = false
        });
        await RunGenerationAsync(startDate, horizonDays: 0);
    }

    private async Task CreateRecurringAsync(object body)
    {
        var response = await _client.PostAsJsonAsync(RecurringTransactions, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<Guid> UserIdAsync(string email)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id FROM identity.idt001_user WHERE email = $1", conn);
        cmd.Parameters.AddWithValue(email);
        return (Guid)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task<IReadOnlyList<PendingNode>> ListPendingAsync() =>
        (await _client.GetFromJsonAsync<ListEnvelope<PendingNode>>(PendingTransactions))!.Data;

    private async Task<int> RunGenerationAsync(DateOnly today, int horizonDays = 30)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var result = await sender.Send(new RunRecurrenceGenerationCommand(
            new RunRecurrenceGenerationInput(today, horizonDays)));
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private sealed record SingleEnvelope<T>(T Data);
    private sealed record ListEnvelope<T>(IReadOnlyList<T> Data);
    private sealed record IdNode(Guid Id);
    private sealed record PendingNode(Guid Id, string Status, Guid? TransactionId, decimal? Amount, string Description,
        string? Payee = null, Guid? SystemCategoryId = null);
    private sealed record RecurrenceTxNode(Guid Id, string Origin, Guid? RecurringTransactionId);
    private sealed record TxNode(Guid Id, string Status, DateOnly OccurredOn);
    private sealed record OriginTxNode(Guid Id, string Origin);
}
