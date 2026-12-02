namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>
/// Each account's posted balance at the end of each month. <c>Months</c> are <c>yyyy-MM</c>, oldest first, and
/// each account's <c>Balances</c> line up with them.
/// </summary>
public sealed record AccountBalancesDto(IReadOnlyList<string> Months, IReadOnlyList<AccountBalanceSeriesDto> Accounts);

public sealed record AccountBalanceSeriesDto(Guid AccountId, IReadOnlyList<decimal> Balances);
