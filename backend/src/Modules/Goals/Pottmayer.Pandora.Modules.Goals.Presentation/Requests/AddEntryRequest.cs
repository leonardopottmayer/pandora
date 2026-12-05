namespace Pottmayer.Pandora.Modules.Goals.Presentation.Requests;

public sealed record AddEntryRequest(DateOnly OccurredOn, TimeOnly? OccurredAt, decimal? Value, string? Note);
