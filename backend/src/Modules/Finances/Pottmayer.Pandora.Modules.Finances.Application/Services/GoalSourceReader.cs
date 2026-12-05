using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Services;

/// <summary>The Finances side of the Goals G2 sources, with the same sums as the budgets and investment charts.</summary>
public sealed class GoalSourceReader(IUnitOfWorkFactory factory) : IGoalSourceReader
{
    public async Task<BudgetSeries?> BudgetAsync(Guid userId, Guid categoryId, string currency, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var periods = await factory.ExecuteAsync(FinancesModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IBudgetRepository>().GetStartedAsync(userId, currency, to, token), cancellationToken: ct);
        var mine = periods.Where(p => p.CategoryId == categoryId).OrderBy(p => p.StartsOn).ToList();
        if (mine.Count == 0) return null;

        // OR-2/OR-3: the card 1 spending, a child's entries counted in its parent too.
        var rows = await LedgerAnalytics.LoadAsync(factory, userId, new LedgerFilter(currency, [], [], [categoryId]), from, to, ct);
        var spent = rows.Where(r => r.CategoryId == categoryId || r.RootCategoryId == categoryId)
            .GroupBy(r => r.OccurredOn)
            .Select(g => new FinanceDayValue(g.Key, g.Sum(r => r.Spent)))
            .Where(d => d.Value != 0)
            .OrderBy(d => d.Day)
            .ToList();
        return new BudgetSeries([.. mine.Select(p => new BudgetPeriod(p.StartsOn, p.Amount))], spent);
    }

    public async Task<IReadOnlyList<FinanceDayValue>> ContributionsAsync(Guid userId, string currency, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var portfolio = await factory.ExecuteAsync(FinancesModule.DatabaseKey,
            (ctx, token) => Portfolio.LoadAsync(ctx, userId, currency, token), cancellationToken: ct);
        return [.. portfolio.Movements.SelectMany(g => g)
            .Where(m => m.LedgerKind == TransactionKind.InvestmentContribution && m.NetAmount is not null && m.OccurredOn >= from && m.OccurredOn <= to)
            .GroupBy(m => m.OccurredOn)
            .Select(g => new FinanceDayValue(g.Key, g.Sum(m => m.NetAmount!.Value)))
            .OrderBy(d => d.Day)];
    }

    public Task<BalanceSeries?> BalanceAsync(Guid userId, Guid accountId, DateOnly from, DateOnly today, CancellationToken ct = default) =>
        factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var account = await ctx.AcquireRepository<IAccountRepository>().FindByIdForUserAsync(accountId, userId, token);
            if (account is null) return null;

            var currency = account.Currency.Value;
            var thisMonth = new DateOnly(today.Year, today.Month, 1);
            var sums = (await ctx.AcquireRepository<ILedgerAnalyticsReader>().AccountMonthSumsAsync(userId, currency, thisMonth.AddDays(-1), token))
                .Where(s => s.AccountId == accountId)
                .ToList();

            // GO-13: the posted balance at each closed month end, then today's total with the open positions.
            var values = new List<FinanceDayValue>();
            var firstMonth = new DateOnly(from.Year, from.Month, 1);
            var running = sums.Where(s => s.Month < firstMonth).Sum(Signed);
            for (var month = firstMonth; month < thisMonth; month = month.AddMonths(1))
            {
                running += sums.Where(s => s.Month == month).Sum(Signed);
                values.Add(new FinanceDayValue(month.AddMonths(1).AddDays(-1), running));
            }

            var posted = await ctx.AcquireRepository<ITransactionRepository>().GetPostedBalanceAsync(accountId, userId, token);
            var positions = await ctx.AcquireRepository<IPositionRepository>().ListAsync(userId, accountId, openOnly: true, token);
            var positionsValue = (await PositionReader.ReadAsync(ctx, userId, positions, token)).Sum(p => p.CurrentValue);
            values.Add(new FinanceDayValue(today, posted + positionsValue));
            return (BalanceSeries?)new BalanceSeries(currency, values);
        }, cancellationToken: ct);

    public Task<GoalSourceOptions> OptionsAsync(Guid userId, DateOnly today, CancellationToken ct = default) =>
        factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var accounts = (await ctx.AcquireRepository<IAccountRepository>().GetAllForUserAsync(userId, includeArchived: false, token))
                .OrderBy(a => a.DisplayOrder).ThenBy(a => a.Name).ToList();
            var currencies = accounts.Select(a => a.Currency.Value).Distinct().Order().ToList();

            var system = await ctx.AcquireRepository<ISystemCategoryReader>().GetAllAsync(null, includeInactive: true, token);
            var user = await ctx.AcquireRepository<IUserCategoryRepository>().GetAllForUserAsync(userId, includeInactive: true, token);
            var names = system.Select(c => (c.Id, c.Name)).Concat(user.Select(c => (c.Id, c.Name))).ToDictionary(c => c.Id, c => c.Name);

            var budgets = new List<BudgetOption>();
            foreach (var currency in currencies)
            {
                var periods = await ctx.AcquireRepository<IBudgetRepository>().GetStartedAsync(userId, currency, today, token);
                // The period in force today; an empty one ended the budget (OR-6).
                budgets.AddRange(periods.GroupBy(p => p.CategoryId)
                    .Select(g => g.MaxBy(p => p.StartsOn)!)
                    .Where(p => p.Amount is not null)
                    .Select(p => new BudgetOption(p.CategoryId, names.GetValueOrDefault(p.CategoryId, "?"), currency, p.Amount!.Value)));
            }

            return new GoalSourceOptions(
                [.. budgets.OrderBy(b => b.Name)],
                [.. accounts.Select(a => new AccountOption(a.Id, a.Name, a.Currency.Value))],
                currencies);
        }, cancellationToken: ct);

    private static decimal Signed(AccountMonthSum sum) => sum.Amount * TransactionKind.FromValue(sum.Kind).Sign;
}
