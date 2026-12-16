using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

public sealed record PendingTransactionDto(
    Guid Id,
    string Source,
    Guid? RecurringTransactionId,
    Guid? AccountId,
    Guid? CardId,
    string Kind,
    decimal? Amount,
    string Currency,
    DateOnly OccurredOn,
    string Description,
    string? Payee,
    string? Notes,
    Guid? SystemCategoryId,
    Guid? UserCategoryId,
    Guid? SuggestedStatementId,
    string OriginalPayload,
    string Status,
    DateTimeOffset? DecidedAt,
    Guid? DecidedBy,
    string? RejectionReason,
    Guid? TransactionId,
    // import provenance / dedup (null for recurrence-sourced suggestions)
    Guid? ImportRowId,
    string? DedupStatus,
    Guid? DuplicateOfTransactionId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    // Filled by the list query; zero elsewhere.
    int AttachmentCount = 0,
    // The suggestion this one may repeat (e.g. a receipt read by AI and the same line imported later).
    Guid? DuplicateOfPendingId = null)
{
    public static PendingTransactionDto From(PendingTransaction p) => new(
        p.Id,
        p.Source.Value,
        p.RecurringTransactionId,
        p.AccountId,
        p.CardId,
        p.Kind,
        p.Amount,
        p.Currency,
        p.OccurredOn,
        p.Description,
        p.Payee,
        p.Notes,
        p.SystemCategoryId,
        p.UserCategoryId,
        p.SuggestedStatementId,
        p.OriginalPayload,
        p.Status.Value,
        p.DecidedAt,
        p.DecidedBy,
        p.RejectionReason,
        p.TransactionId,
        p.ImportRowId,
        p.DedupStatus?.Value,
        p.DuplicateOfTransactionId,
        p.CreatedAt,
        p.UpdatedAt,
        DuplicateOfPendingId: p.DuplicateOfPendingId);
}
