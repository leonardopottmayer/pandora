namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>At the end of a month (<c>yyyy-MM</c>): the posted balance of the accounts and the value of the investments.</summary>
public sealed record NetWorthMonthDto(string Month, decimal Accounts, decimal Investments);

/// <summary>
/// What moved through the portfolio in a month (<c>yyyy-MM</c>), as cash: bought, redeemed (sales, redemptions and
/// maturities, net of tax and costs) and received as income (net).
/// </summary>
public sealed record InvestmentFlowMonthDto(string Month, decimal Contributed, decimal Redeemed, decimal Income);
