using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Services;

/// <summary>What a chart sums: one currency, optionally narrowed to some accounts, cards and categories.</summary>
public sealed record LedgerFilter(
    string Currency,
    IReadOnlyCollection<Guid> AccountIds,
    IReadOnlyCollection<Guid> CardIds,
    IReadOnlyCollection<Guid> CategoryIds);

/// <summary>A ledger sum with the category it rolls up to (a child sums into its parent).</summary>
internal sealed record ChartRow(DateOnly OccurredOn, string Kind, Guid? CategoryId, Guid? RootCategoryId, decimal Amount)
{
    /// <summary>What it adds to spending: a purchase adds, a refund takes away, income adds nothing.</summary>
    public decimal Spent => Kind == TransactionKind.Expense.Value ? Amount
        : Kind == TransactionKind.Refund.Value ? -Amount
        : 0;

    public decimal Earned => Kind == TransactionKind.Income.Value ? Amount : 0;

    public static ChartRow From(
        DateOnly occurredOn, string kind, Guid? categoryId, IReadOnlyDictionary<Guid, Guid> roots, decimal amount) =>
        new(occurredOn, kind, categoryId, categoryId is { } id ? roots.GetValueOrDefault(id, id) : null, amount);
}

/// <summary>Loads the ledger sums behind the charts, with each entry's category and its root.</summary>
internal static class LedgerAnalytics
{
    private const int MaxDays = 5 * 366;

    /// <summary>A daily rule started years ago walks thousands of dates; this stops a broken rule from spinning.</summary>
    private const int MaxSteps = 20_000;

    public static Error? Validate(LedgerFilter filter, DateOnly from, DateOnly to)
    {
        if (!CurrencyCode.TryCreate(filter.Currency, out _)) return AnalyticsErrors.InvalidCurrency;
        if (from > to || to.DayNumber - from.DayNumber > MaxDays) return AnalyticsErrors.InvalidPeriod;
        return null;
    }

    /// <summary>A filter with only a currency, for the charts that are not about spending.</summary>
    public static LedgerFilter CurrencyOnly(string currency) => new(currency, [], [], []);

    /// <summary>The first and last day of the month containing <paramref name="day"/>.</summary>
    public static (DateOnly From, DateOnly To) Month(DateOnly day) => Months(day, 1);

    /// <summary>The first and last day of the <paramref name="months"/> months ending in <paramref name="until"/>'s month.</summary>
    public static (DateOnly From, DateOnly To) Months(DateOnly until, int months)
    {
        var last = new DateOnly(until.Year, until.Month, 1);
        return (last.AddMonths(-(Math.Max(months, 1) - 1)), last.AddMonths(1).AddDays(-1));
    }

    public static async Task<IReadOnlyList<ChartRow>> LoadAsync(
        IUnitOfWorkFactory factory, Guid userId, LedgerFilter filter, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var (sums, roots) = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var sums = await ctx.AcquireRepository<ILedgerAnalyticsReader>().SumAsync(
                userId, filter.Currency, from, to, new LedgerPlaces(filter.AccountIds, filter.CardIds), token);

            return (sums, await LoadCategoryRootsAsync(ctx, userId, token));
        }, cancellationToken: ct);

        var rows = sums.Select(s => ChartRow.From(s.OccurredOn, s.Kind, s.SystemCategoryId ?? s.UserCategoryId, roots, s.Amount));

        // A category in the filter takes its children with it, so filtering by "Housing" keeps "Rent".
        if (filter.CategoryIds.Count > 0)
            rows = rows.Where(r => r.CategoryId is { } id && (filter.CategoryIds.Contains(id) || filter.CategoryIds.Contains(r.RootCategoryId!.Value)));

        return rows.ToList();
    }

    /// <summary>Each category, of the system or the user, with its top-level one (itself when it has no parent).</summary>
    public static async Task<IReadOnlyDictionary<Guid, Guid>> LoadCategoryRootsAsync(
        IDataContext ctx, Guid userId, CancellationToken ct)
    {
        var system = await ctx.AcquireRepository<ISystemCategoryReader>().GetAllAsync(null, includeInactive: true, ct);
        var user = await ctx.AcquireRepository<IUserCategoryRepository>().GetAllForUserAsync(userId, includeInactive: true, ct);
        return system.Select(c => (c.Id, Root: c.ParentCategoryId ?? c.Id))
            .Concat(user.Select(c => (c.Id, Root: c.ParentCategoryId ?? c.Id)))
            .ToDictionary(c => c.Id, c => c.Root);
    }

    /// <summary>
    /// The spending per category, largest first: each root with its children in it, or, opened on a parent, its
    /// own entries and each child's.
    /// </summary>
    public static IReadOnlyList<CategoryAmountDto> SpentByCategory(IEnumerable<ChartRow> rows, bool opened) =>
        [.. rows
            .GroupBy(r => opened ? r.CategoryId : r.RootCategoryId)
            .Select(g => new CategoryAmountDto(g.Key, g.Sum(r => r.Spent), !opened && g.Any(r => r.CategoryId != r.RootCategoryId)))
            // A category whose refunds outweigh its purchases has nothing to draw in a share of spending.
            .Where(s => s.Amount > 0)
            .OrderByDescending(s => s.Amount)];

    /// <summary>The <paramref name="months"/> month starts ending in <paramref name="until"/>'s month, oldest first.</summary>
    public static IEnumerable<DateOnly> MonthStarts(DateOnly until, int months)
    {
        var (from, _) = Months(until, months);
        for (var m = from; m <= until; m = m.AddMonths(1))
            yield return m;
    }

    /// <summary>The rule's dates that fall in the period, walking from its start like the generator does.</summary>
    public static IReadOnlyList<DateOnly> OccurrencesIn(RecurringTransaction recurring, DateOnly from, DateOnly to)
    {
        var rule = recurring.GetRule();
        var dates = new List<DateOnly>();
        var date = rule.StartDate;
        for (var n = 0; date <= to && n < MaxSteps && !rule.IsTerminated(date, n); n++, date = rule.NextOccurrenceAfter(date))
        {
            if (date >= from) dates.Add(date);
        }
        return dates;
    }
}
