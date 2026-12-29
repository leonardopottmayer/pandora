namespace Pottmayer.Pandora.Modules.Finances.Presentation.Requests;

public sealed record CollectionTransactionsRequest(IReadOnlyList<Guid> TransactionIds);
