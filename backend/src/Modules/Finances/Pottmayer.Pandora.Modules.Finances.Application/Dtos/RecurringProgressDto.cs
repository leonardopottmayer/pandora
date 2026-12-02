namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>
/// The month's recurring purchases: what they commit and what was already posted. <c>Committed</c> takes, for each
/// one, the larger of what it is expected to cost and what was posted, so a bill that came higher counts as it came.
/// </summary>
public sealed record RecurringProgressDto(decimal Committed, decimal Posted, IReadOnlyList<RecurringItemDto> Items);

/// <param name="Expected">The template's amount times its occurrences in the month; 0 when it has no amount.</param>
public sealed record RecurringItemDto(Guid Id, string Name, decimal Expected, decimal Posted, bool IsEstimate);
