namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>One month's income and spending (purchases minus refunds); <c>Month</c> is <c>yyyy-MM</c>.</summary>
public sealed record CashFlowMonthDto(string Month, decimal Income, decimal Expense);
