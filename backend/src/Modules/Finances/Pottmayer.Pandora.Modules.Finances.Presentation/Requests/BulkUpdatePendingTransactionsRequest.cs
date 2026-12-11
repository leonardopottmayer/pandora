namespace Pottmayer.Pandora.Modules.Finances.Presentation.Requests;

public sealed record BulkUpdatePendingTransactionsRequest(
    IReadOnlyList<Guid> Ids,
    string? Description = null,
    string? Payee = null,
    string? Notes = null,
    Guid? SystemCategoryId = null,
    Guid? UserCategoryId = null);
