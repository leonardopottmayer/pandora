namespace Pottmayer.Pandora.Modules.Finances.Presentation.Requests;

public sealed record SetTransactionCollectionsRequest(IReadOnlyList<Guid> CollectionIds);
