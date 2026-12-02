namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>A category's spending month by month (its subcategories included), and the monthly average.</summary>
public sealed record CategoryTrendDto(IReadOnlyList<MonthAmountDto> Months, decimal Average);

/// <summary>An amount in one month; <c>Month</c> is <c>yyyy-MM</c>.</summary>
public sealed record MonthAmountDto(string Month, decimal Amount);
