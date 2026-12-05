namespace Pottmayer.Pandora.Modules.Finances.Abstractions.Ports;

/// <summary>
/// The Finances numbers a goal can follow (Goals G2): a budget's spending and amounts, contributions and an
/// account's balance, day by day. Permissions are the caller's to check: this port reads, it does not authorize.
/// </summary>
public interface IGoalSourceReader
{
    /// <summary>
    /// A budget's periods (OR-6) and its spending per day (OR-2, OR-3) in the range; null when the category never had
    /// a budget in the currency.
    /// </summary>
    Task<BudgetSeries?> BudgetAsync(Guid userId, Guid categoryId, string currency, DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>The contributions (<c>investment-contribution</c>) per day in the currency, across all accounts.</summary>
    Task<IReadOnlyList<FinanceDayValue>> ContributionsAsync(Guid userId, string currency, DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>
    /// The account's posted balance at each month end from <paramref name="from"/>'s month to the month before
    /// <paramref name="today"/>, then its total today (posted + open positions, INV-7); null when the account is gone.
    /// </summary>
    Task<BalanceSeries?> BalanceAsync(Guid userId, Guid accountId, DateOnly from, DateOnly today, CancellationToken ct = default);

    /// <summary>What a goal can follow: the budgets in force today, the active accounts and their currencies.</summary>
    Task<GoalSourceOptions> OptionsAsync(Guid userId, DateOnly today, CancellationToken ct = default);
}

public sealed record FinanceDayValue(DateOnly Day, decimal Value);

/// <param name="Amount">Null ends the budget from that month on (OR-6).</param>
public sealed record BudgetPeriod(DateOnly StartsOn, decimal? Amount);

public sealed record BudgetSeries(IReadOnlyList<BudgetPeriod> Periods, IReadOnlyList<FinanceDayValue> Spent);

public sealed record BalanceSeries(string Currency, IReadOnlyList<FinanceDayValue> Values);

public sealed record BudgetOption(Guid CategoryId, string Name, string Currency, decimal Amount);

public sealed record AccountOption(Guid Id, string Name, string Currency);

public sealed record GoalSourceOptions(IReadOnlyList<BudgetOption> Budgets, IReadOnlyList<AccountOption> Accounts, IReadOnlyList<string> Currencies);
