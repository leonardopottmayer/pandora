using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Files;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Finances;

/// <summary>
/// The receipt reader (docs/projects/2026-12-16-receipt-reader) with a fake AI: the setting off by default,
/// reading on upload when on, the manual read, the card from the last four digits, possible duplicates both
/// ways, approving only with a target, and a rejected receipt going back to the queue.
/// </summary>
[Collection("Integration")]
public sealed class ReceiptReaderTests : IAsyncLifetime
{
    private const string Attachments = "/api/v1/finances/attachments";
    private const string Preferences = "/api/v1/finances/preferences";
    private const string Pending = "/api/v1/finances/pending-transactions";
    private const string Accounts = "/api/v1/finances/accounts";
    private const string Cards = "/api/v1/finances/cards";
    private const string Transactions = "/api/v1/finances/transactions";
    private const string Imports = "/api/v1/finances/imports";

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];
    private static readonly DateOnly Day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;
    private readonly FakeReading _ai = new();

    public ReceiptReaderTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<IFileReading>(_ai)));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public async Task DisposeAsync() { _client.Dispose(); await _host.DisposeAsync(); }

    [Fact]
    public async Task Reading_on_arrival_is_off_by_default_and_follows_the_setting()
    {
        await AuthAsync("receipt1");
        Assert.False((await _client.GetFromJsonAsync<Envelope<PreferencesNode>>(Preferences))!.Data.ReadReceiptsWithAi);

        var queued = await UploadAsync("receipt");
        Assert.Null(queued.PendingTransactionId);
        Assert.Equal(0, _ai.Calls);

        await SetReadingAsync(true);
        _ai.Answer(42.9m, "Padaria X", null);

        var read = await UploadAsync("receipt");
        var pending = Assert.Single(await ListPendingAsync());
        Assert.Equal(pending.Id, read.PendingTransactionId);
        Assert.Equal(pending.Id, read.ReadAs!.Id);
        Assert.Equal((42.9m, "Padaria X", Day, "manual", "expense"), (pending.Amount!.Value, pending.Description, pending.OccurredOn, pending.Source, pending.Kind));
        Assert.Null(pending.AccountId);
        Assert.Null(pending.CardId);
        Assert.Equal(1, pending.AttachmentCount);

        // A bill is not a receipt: it stays queued even with the setting on.
        Assert.Null((await UploadAsync("bill")).PendingTransactionId);
        Assert.Equal(1, _ai.Calls);
    }

    [Fact]
    public async Task A_failed_reading_leaves_the_file_queued()
    {
        await AuthAsync("receipt2");
        await SetReadingAsync(true);
        _ai.Reply = Result<string>.Success("I cannot read this.");

        var queued = await UploadAsync("receipt");
        Assert.Null(queued.PendingTransactionId);
        Assert.Empty(await ListPendingAsync());

        var manual = await _client.PostAsync($"{Attachments}/{queued.Id}/read", null);
        Assert.Equal(HttpStatusCode.BadRequest, manual.StatusCode);
        Assert.Contains("Attachments.ReceiptUnreadable", await manual.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_manual_read_works_with_the_setting_off_and_picks_the_card_by_its_last_four()
    {
        await AuthAsync("receipt3");
        var account = await CreateAccountAsync();
        var card = await CreateCardAsync(account, "Black");
        await AddNumberAsync(card, "1234");
        var other = await CreateCardAsync(account, "Gold");
        await AddNumberAsync(other, "9999");
        _ai.Answer(80m, "Mercado", "1234");

        var queued = await UploadAsync("invoice");
        var pending = await ReadAsync(queued.Id);

        Assert.Equal(card, pending.CardId);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsync($"{Attachments}/{queued.Id}/read", null)).StatusCode);

        // Approving moves the receipt onto the transaction.
        var approve = await _client.PostAsJsonAsync($"{Pending}/{pending.Id}/approve", new { });
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        var tx = (await approve.Content.ReadFromJsonAsync<Envelope<IdNode>>())!.Data.Id;
        Assert.Single(await ListAttachmentsAsync($"transactionId={tx}"));
    }

    [Fact]
    public async Task Two_cards_with_the_same_last_four_leave_the_target_empty_until_the_user_picks_one()
    {
        await AuthAsync("receipt4");
        var account = await CreateAccountAsync();
        var card = await CreateCardAsync(account, "Black");
        await AddNumberAsync(card, "1234");
        await AddNumberAsync(await CreateCardAsync(account, "Gold"), "1234");
        _ai.Answer(15m, null, "1234");

        var pending = await ReadAsync((await UploadAsync("receipt")).Id);
        Assert.Null(pending.CardId);
        Assert.Equal("Recibo", pending.Description);

        var approve = await _client.PostAsJsonAsync($"{Pending}/{pending.Id}/approve", new { });
        Assert.Equal(HttpStatusCode.BadRequest, approve.StatusCode);
        Assert.Contains("PendingTransactions.TargetRequired", await approve.Content.ReadAsStringAsync());

        var update = await _client.PutAsJsonAsync($"{Pending}/{pending.Id}", new
        {
            kind = "expense", amount = 15m, occurredOn = Day, description = "Farmácia", cardId = card,
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal(card, (await update.Content.ReadFromJsonAsync<Envelope<PendingNode>>())!.Data.CardId);

        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{Pending}/{pending.Id}/approve", new { })).StatusCode);
    }

    [Fact]
    public async Task A_receipt_matching_a_transaction_or_a_suggestion_is_a_possible_duplicate()
    {
        await AuthAsync("receipt5");
        var account = await CreateAccountAsync();
        var tx = await CreateTransactionAsync(account, 30m);
        _ai.Answer(30m, "Groceries", null);

        var first = await ReadAsync((await UploadAsync("receipt")).Id);
        Assert.Equal(("suspected", tx), (first.DedupStatus, first.DuplicateOfTransactionId));

        _ai.Answer(55m, "Posto", null);
        var second = await ReadAsync((await UploadAsync("receipt")).Id);
        Assert.Null(second.DuplicateOfTransactionId);
        var third = await ReadAsync((await UploadAsync("receipt")).Id);
        Assert.Equal(("suspected", second.Id), (third.DedupStatus, third.DuplicateOfPendingId));
    }

    [Fact]
    public async Task An_import_after_a_receipt_flags_the_receipt_suggestion()
    {
        await AuthAsync("receipt6");
        var account = await CreateAccountAsync();
        _ai.Answer(123.45m, "Loja", null);
        var receipt = await ReadAsync((await UploadAsync("receipt")).Id);

        var ofx = string.Join("\n",
            "OFXHEADER:100", "DATA:OFXSGML", "VERSION:151", "ENCODING:UTF-8", "<OFX>", "<BANKMSGSRSV1>", "<STMTTRNRS>", "<STMTRS>",
            "<FI><FID>077</FID><ORG>Banco Inter</ORG></FI>", "<BANKTRANLIST>", "<STMTTRN>", "<TRNTYPE>DEBIT",
            $"<DTPOSTED>{Day:yyyyMMdd}", "<TRNAMT>-123.45", "<FITID>RC-001", "<MEMO>LOJA", "</STMTTRN>",
            "</BANKTRANLIST>", "</STMTRS>", "</STMTTRNRS>", "</BANKMSGSRSV1>", "</OFX>");
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(ofx));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", "inter.ofx");
        form.Add(new StringContent(account.ToString()), "accountId");
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsync(Imports, form)).StatusCode);
        await using (var scope = _host.Services.CreateAsyncScope())
            Assert.True((await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RunImportParsingCommand())).IsSuccess);

        var imported = Assert.Single(await ListPendingAsync(), p => p.Source == "import");
        Assert.Equal(("suspected", receipt.Id), (imported.DedupStatus, imported.DuplicateOfPendingId));
    }

    [Fact]
    public async Task Rejecting_a_receipt_suggestion_puts_the_file_back_in_the_queue()
    {
        await AuthAsync("receipt7");
        _ai.Answer(9.9m, "Café", null);
        var queued = await UploadAsync("receipt");
        var pending = await ReadAsync(queued.Id);
        Assert.Empty(await ListAttachmentsAsync("queued=true"));

        var reject = await _client.PostAsJsonAsync($"{Pending}/{pending.Id}/reject", new { reason = "wrong" });
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        Assert.Equal(queued.Id, Assert.Single(await ListAttachmentsAsync("queued=true")).Id);
    }

    [Fact]
    public async Task The_telegram_queue_says_what_it_read()
    {
        await AuthAsync("receipt8");
        await SetReadingAsync(true);
        _ai.Answer(42.9m, "Padaria X", null);
        var userId = await UserIdAsync("receipt8@example.com");

        await using var scope = _host.Services.CreateAsyncScope();
        var queue = scope.ServiceProvider.GetServices<IAssistantFileQueue>().Single();
        var result = await queue.EnqueueAsync(new SharedFile(userId, "foto.jpg", "image/jpeg", Jpeg, "comprovante"));

        Assert.Equal(new EnqueueResult(true, $"R$ 42,90 · Padaria X · {Day:dd/MM}"), result);
    }

    // ── helpers ──

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<Guid> UserIdAsync(string email)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id FROM identity.idt001_user WHERE email = $1", conn);
        cmd.Parameters.AddWithValue(email);
        return (Guid)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task SetReadingAsync(bool on) =>
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync(Preferences, new { readReceiptsWithAi = on })).StatusCode);

    private async Task<AttachmentNode> UploadAsync(string kind)
    {
        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(Jpeg);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(content, "file", "recibo.jpg");
        form.Add(new StringContent(kind), "kind");
        var response = await _client.PostAsync(Attachments, form);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<AttachmentNode>>())!.Data;
    }

    private async Task<PendingNode> ReadAsync(Guid attachmentId)
    {
        var response = await _client.PostAsync($"{Attachments}/{attachmentId}/read", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<PendingNode>>())!.Data;
    }

    private async Task<IReadOnlyList<PendingNode>> ListPendingAsync() =>
        (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<PendingNode>>>(Pending))!.Data;

    private async Task<IReadOnlyList<AttachmentNode>> ListAttachmentsAsync(string query) =>
        (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<AttachmentNode>>>($"{Attachments}?{query}"))!.Data;

    private async Task<Guid> CreateAccountAsync()
    {
        var response = await _client.PostAsJsonAsync(Accounts, new { name = "Checking", type = "checking", currency = "BRL", displayOrder = 0 });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<IdNode>>())!.Data.Id;
    }

    private async Task<Guid> CreateCardAsync(Guid accountId, string name)
    {
        var response = await _client.PostAsJsonAsync(Cards, new { name, closingDay = 10, dueDay = 20, currency = "BRL", creditLimit = 5000m, accountId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<IdNode>>())!.Data.Id;
    }

    private async Task AddNumberAsync(Guid cardId, string lastFour) =>
        Assert.Equal(HttpStatusCode.OK,
            (await _client.PostAsJsonAsync($"{Cards}/{cardId}/numbers", new { kind = "virtual", lastFour })).StatusCode);

    private async Task<Guid> CreateTransactionAsync(Guid accountId, decimal amount)
    {
        var response = await _client.PostAsJsonAsync(Transactions, new { accountId, kind = "expense", amount, occurredOn = Day, description = "Groceries" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Envelope<IdNode>>())!.Data.Id;
    }

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record PreferencesNode(bool ReadReceiptsWithAi);
    private sealed record AttachmentNode(Guid Id, Guid? PendingTransactionId, string Kind, PendingNode? ReadAs);
    private sealed record PendingNode(
        Guid Id, string Source, string Kind, decimal? Amount, string Description, DateOnly OccurredOn, Guid? AccountId, Guid? CardId,
        string? DedupStatus, Guid? DuplicateOfTransactionId, Guid? DuplicateOfPendingId, int AttachmentCount);

    private sealed class FakeReading : IFileReading
    {
        public Result<string> Reply { get; set; } = Result<string>.Success("{}");
        public int Calls { get; private set; }

        public void Answer(decimal amount, string? merchant, string? lastFour) =>
            Reply = Result<string>.Success(System.Text.Json.JsonSerializer.Serialize(new
            {
                amount, currency = "BRL", date = Day.ToString("yyyy-MM-dd"), merchant, cardLastFour = lastFour,
            }));

        public Task<Result<string>> ReadAsync(Guid userId, string instruction, string contentType, byte[] content, CancellationToken ct = default)
        {
            Calls++;
            return Task.FromResult(Reply);
        }
    }
}
