namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>
/// Spending accumulated day by day: index 0 is day 1. <see cref="Current"/> covers the whole chosen month
/// (the front cuts it at today) and <see cref="Previous"/> the month before.
/// </summary>
public sealed record SpendingPaceDto(IReadOnlyList<decimal> Current, IReadOnlyList<decimal> Previous);
