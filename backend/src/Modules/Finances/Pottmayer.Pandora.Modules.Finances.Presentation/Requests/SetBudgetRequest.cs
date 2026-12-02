namespace Pottmayer.Pandora.Modules.Finances.Presentation.Requests;

/// <param name="Amount">The monthly budget; null removes it from the month on.</param>
public sealed record SetBudgetRequest(DateOnly Month, decimal? Amount);
