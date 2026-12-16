using System.Text.Json;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Auditing;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.ReadReceipt;

public sealed class ReadReceiptCommandHandler(
    IUnitOfWorkFactory factory,
    ILibrary library,
    IFileReading fileReading,
    TimeProvider timeProvider)
    : CommandHandlerBase<ReadReceiptCommand, PendingTransactionDto>
{
    /// <summary>How far apart, in days, two movements with the same amount may be and still look like one.</summary>
    public const int DuplicateDayWindow = 3;

    private const string DefaultCurrency = "BRL";
    private const string DefaultDescription = "Recibo";

    protected override async Task<Result<PendingTransactionDto>> HandleAsync(ReadReceiptCommand request, CancellationToken ct)
    {
        var input = request.Input;

        var attachment = await factory.ExecuteAsync(FinancesModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IAttachmentRepository>().FindByIdForUserAsync(input.AttachmentId, input.UserId, token),
            cancellationToken: ct);
        if (attachment is null) return Fail(AttachmentErrors.NotFound);
        if (!attachment.IsQueued) return Fail(AttachmentErrors.AlreadyAssigned);

        var file = await library.OpenAsync(input.UserId, attachment.LibraryFileId, ct: ct);
        if (file is null) return Fail(AttachmentErrors.LibraryFileNotFound);
        if (!IsImageOrPdf(file.ContentType)) return Fail(AttachmentErrors.UnsupportedType);

        var answer = await fileReading.ReadAsync(input.UserId, ReceiptFields.Instruction, file.ContentType, file.Content, ct);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        // The Assistant's own error (no key, AI off) tells the user what to fix; a bad answer does not.
        if (!answer.IsSuccess) return Fail([.. answer.Errors]);
        if (ReceiptFields.Parse(answer.Value!, today) is not { } fields)
            return Fail(AttachmentErrors.ReceiptUnreadable);

        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var stored = await ctx.AcquireRepository<IAttachmentRepository>().FindByIdForUserAsync(input.AttachmentId, input.UserId, token);
            if (stored is null) return Fail(AttachmentErrors.NotFound);
            if (!stored.IsQueued) return Fail(AttachmentErrors.AlreadyAssigned);

            var card = await MatchCardAsync(ctx, input.UserId, fields.CardLastFour, token);
            var currency = card?.Currency.Value ?? fields.Currency ?? DefaultCurrency;
            var description = fields.Merchant ?? DefaultDescription;
            var payload = JsonSerializer.Serialize(new
            {
                source = "receipt", fields.Amount, currency, fields.OccurredOn, fields.Merchant, fields.CardLastFour,
            });

            var pending = PendingTransaction.CreateManual(
                input.UserId, null, card?.Id, TransactionKind.Expense.Value, fields.Amount, currency,
                fields.OccurredOn, description, payload, timeProvider);
            var (duplicateTx, duplicatePending) = await FindDuplicateAsync(ctx, input.UserId, card?.Id, fields, token);
            if (duplicateTx is not null || duplicatePending is not null)
                pending.MarkSuspectedDuplicate(duplicateTx, duplicatePending);
            await ctx.AcquireRepository<IPendingTransactionRepository>().AddAsync(pending, token);

            var now = timeProvider.GetUtcNow();
            await ctx.RecordAsync(input.UserId, input.UserId, PendingTransactionEvents.EntityType, pending.Id,
                PendingTransactionEvents.Created, now, new { source = "receipt" }, ct: token);

            stored.AssignTo(null, pending.Id, null);
            await ctx.AcquireRepository<IAttachmentRepository>().UpdateAsync(stored, token);
            await AttachmentOwners.RecordAsync(ctx, stored, file.FileName, added: true, now, token);

            return Ok(PendingTransactionDto.From(pending));
        }, cancellationToken: ct);
    }

    /// <summary>The one active card whose number ends in <paramref name="lastFour"/>; none when zero or several match.</summary>
    private static async Task<Card?> MatchCardAsync(IDataContext ctx, Guid userId, string? lastFour, CancellationToken ct)
    {
        if (lastFour is null) return null;
        var cardIds = (await ctx.AcquireRepository<ICardNumberRepository>().GetActiveByLastFourAsync(userId, lastFour, ct))
            .Select(n => n.CardId).Distinct().ToList();
        if (cardIds.Count != 1) return null;

        var card = await ctx.AcquireRepository<ICardRepository>().FindByIdForUserAsync(cardIds[0], userId, ct);
        return card is { IsArchived: false } ? card : null;
    }

    /// <summary>A transaction, else a still-pending suggestion, with the same amount within the day window.</summary>
    private static async Task<(Guid? TransactionId, Guid? PendingId)> FindDuplicateAsync(
        IDataContext ctx, Guid userId, Guid? cardId, ReceiptFields fields, CancellationToken ct)
    {
        var from = fields.OccurredOn.AddDays(-DuplicateDayWindow);
        var to = fields.OccurredOn.AddDays(DuplicateDayWindow);

        var transactions = await ctx.AcquireRepository<ITransactionRepository>().QueryAsync(
            userId, new TransactionFilter(CardId: cardId, From: from, To: to, Kind: TransactionKind.Expense.Value, Take: 1000), ct);
        if (transactions.FirstOrDefault(t => SameAmount(t.Amount, fields.Amount)) is { } tx)
            return (tx.Id, null);

        var pendings = await ctx.AcquireRepository<IPendingTransactionRepository>().QueryAsync(
            userId, new PendingTransactionFilter(CardId: cardId, From: from, To: to, Take: 1000), ct);
        return pendings.FirstOrDefault(p => p.Amount is { } amount && SameAmount(amount, fields.Amount)) is { } pending
            ? (null, pending.Id)
            : (null, null);
    }

    private static bool SameAmount(decimal a, decimal b) => Math.Abs(Math.Abs(a) - b) <= 0.01m;

    private static bool IsImageOrPdf(string contentType) =>
        contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
        || contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase);
}
