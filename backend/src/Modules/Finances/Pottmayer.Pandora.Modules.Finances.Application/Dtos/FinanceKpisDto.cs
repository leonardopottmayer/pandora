namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>
/// The numbers at the top of the overview, in one currency.
/// </summary>
/// <param name="NetWorth">Posted balances of every account plus the current value of the open positions.</param>
/// <param name="Spent">Spending in the month; for the current month, up to today.</param>
/// <param name="SpentPrevious">Spending in the month before, up to the same day.</param>
/// <param name="Earned">Income in the month.</param>
/// <param name="NextStatement">The unpaid statement due soonest, if any.</param>
public sealed record FinanceKpisDto(
    decimal NetWorth, decimal Spent, decimal SpentPrevious, decimal Earned, NextStatementDto? NextStatement);

public sealed record NextStatementDto(Guid StatementId, Guid CardId, decimal Amount, DateOnly DueDate);
