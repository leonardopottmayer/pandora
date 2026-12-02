using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetNetWorth;

public sealed class GetNetWorthQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetNetWorthQuery, IReadOnlyList<NetWorthMonthDto>>
{
    protected override async Task<Result<IReadOnlyList<NetWorthMonthDto>>> HandleAsync(GetNetWorthQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (from, to) = LedgerAnalytics.Months(input.Until, input.Months);
        if (LedgerAnalytics.Validate(LedgerAnalytics.CurrencyOnly(input.Currency), from, to) is { } error)
            return Fail(error);

        var (portfolio, sums) = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var portfolio = await Portfolio.LoadAsync(ctx, input.UserId, input.Currency, token);
            var sums = await ctx.AcquireRepository<ILedgerAnalyticsReader>().AccountMonthSumsAsync(input.UserId, input.Currency, to, token);
            return (portfolio, sums);
        }, cancellationToken: ct);

        var signed = sums.Where(s => portfolio.AccountIds.Contains(s.AccountId))
            .Select(s => (s.Month, Amount: s.Amount * TransactionKind.FromValue(s.Kind).Sign))
            .ToList();
        var accounts = signed.Where(s => s.Month < from).Sum(s => s.Amount);

        IReadOnlyList<NetWorthMonthDto> months = [.. LedgerAnalytics.MonthStarts(input.Until, input.Months).Select(month =>
        {
            accounts += signed.Where(s => s.Month == month).Sum(s => s.Amount);
            return new NetWorthMonthDto(month.ToString("yyyy-MM"), accounts, portfolio.ValueAt(month.AddMonths(1).AddDays(-1)));
        })];
        return Ok(months);
    }
}
