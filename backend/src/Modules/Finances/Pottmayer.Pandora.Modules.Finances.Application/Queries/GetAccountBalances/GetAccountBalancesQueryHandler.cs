using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetAccountBalances;

public sealed class GetAccountBalancesQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetAccountBalancesQuery, AccountBalancesDto>
{
    protected override async Task<Result<AccountBalancesDto>> HandleAsync(GetAccountBalancesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (from, to) = LedgerAnalytics.Months(input.Until, input.Months);
        if (LedgerAnalytics.Validate(LedgerAnalytics.CurrencyOnly(input.Currency), from, to) is { } error)
            return Fail(error);

        var (accounts, sums) = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var code = CurrencyCode.Create(input.Currency);
            var accounts = (await ctx.AcquireRepository<IAccountRepository>().GetAllForUserAsync(input.UserId, includeArchived: true, token))
                .Where(a => a.Currency == code)
                .ToList();
            var sums = await ctx.AcquireRepository<ILedgerAnalyticsReader>().AccountMonthSumsAsync(input.UserId, input.Currency, to, token);
            return (accounts, sums);
        }, cancellationToken: ct);

        var months = LedgerAnalytics.MonthStarts(input.Until, input.Months).ToList();
        var byAccount = sums.ToLookup(s => s.AccountId);

        var series = accounts
            .OrderBy(a => a.DisplayOrder).ThenBy(a => a.Name)
            .Select(a =>
            {
                var entries = byAccount[a.Id].ToList();
                var running = entries.Where(s => s.Month < from).Sum(Signed);
                var balances = months.Select(m => running += entries.Where(s => s.Month == m).Sum(Signed)).ToList();
                return (Account: a, Balances: balances);
            })
            .Where(s => s.Account.ArchivedAt is null || s.Balances.Any(b => b != 0))
            .Select(s => new AccountBalanceSeriesDto(s.Account.Id, s.Balances))
            .ToList();

        return Ok(new AccountBalancesDto([.. months.Select(m => m.ToString("yyyy-MM"))], series));
    }

    private static decimal Signed(AccountMonthSum sum) => sum.Amount * TransactionKind.FromValue(sum.Kind).Sign;
}
