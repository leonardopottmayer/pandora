using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Services;

/// <summary>Whether a source can be read now (GO-14).</summary>
public static class SourceStatus
{
    public const string Ok = "ok";
    public const string Unavailable = "unavailable";
    public const string Missing = "missing";
}

/// <summary>
/// Turns the Finances figures a goal follows (G2) into what the screens already know: target periods and entries,
/// so the period, pace, streak and projection math on the front stays the same.
/// </summary>
public sealed class GoalSourceFigures(IGoalSourceReader reader, IPermissionChecker permissions)
{
    /// <summary>GO-14: the Finances read permission each source needs.</summary>
    public async Task<bool> CanReadAsync(Guid userId, GoalSource source, CancellationToken ct)
    {
        var permission = source == GoalSource.Budget ? FinancesPermissions.Budgets.Read
            : source == GoalSource.Contributions ? FinancesPermissions.Investments.Read
            : source == GoalSource.Balance ? FinancesPermissions.Accounts.Read
            : null;
        return permission is null || await permissions.HasAsync(userId.ToString(), permission, ct);
    }

    /// <summary>
    /// The goal as the screens see it: a budget goal carries the budget's periods as targets (GO-11). Without
    /// <paramref name="options"/> an account is not checked for being gone.
    /// </summary>
    public async Task<GoalDto> DescribeAsync(Goal goal, DateOnly today, Lazy<Task<GoalSourceOptions>>? options, CancellationToken ct)
    {
        if (!goal.HasSource) return GoalDto.From(goal, SourceStatus.Ok);
        if (!await CanReadAsync(goal.UserId, goal.Source, ct)) return GoalDto.From(goal, SourceStatus.Unavailable);

        if (goal.Source == GoalSource.Budget)
        {
            var budget = await reader.BudgetAsync(goal.UserId, goal.SourceRef!.Value, goal.Currency!, today, today, ct);
            if (budget is null) return GoalDto.From(goal, SourceStatus.Missing);
            // A month without a budget has a target of 0, which the screens show as "no budget".
            return GoalDto.From(goal, SourceStatus.Ok, [.. budget.Periods.Select(p => new GoalTargetDto(p.StartsOn, p.Amount ?? 0, null))]);
        }

        if (goal.Source == GoalSource.Balance && options is not null && !(await options.Value).Accounts.Any(a => a.Id == goal.SourceRef))
            return GoalDto.From(goal, SourceStatus.Missing);
        return GoalDto.From(goal, SourceStatus.Ok);
    }

    /// <summary>The goal's computed entries in the range; none when the source cannot be read (GO-11 to GO-14).</summary>
    public async Task<IReadOnlyList<GoalEntryDto>> EntriesAsync(Goal goal, DateOnly from, DateOnly to, DateOnly today, CancellationToken ct)
    {
        if (!goal.HasSource || !await CanReadAsync(goal.UserId, goal.Source, ct)) return [];

        IReadOnlyList<FinanceDayValue> days;
        if (goal.Source == GoalSource.Budget)
        {
            days = (await reader.BudgetAsync(goal.UserId, goal.SourceRef!.Value, goal.Currency!, from, to, ct))?.Spent ?? [];
        }
        else if (goal.Source == GoalSource.Contributions)
        {
            // A total to reach counts from the day the goal started; a period counts whatever happened in it.
            var start = goal.Shape == GoalShape.Deadline && goal.StartsOn > from ? goal.StartsOn : from;
            days = start > to ? [] : await reader.ContributionsAsync(goal.UserId, goal.Currency!, start, to, ct);
        }
        else
        {
            // GO-13: from the month end before the goal started, so a new goal already has a trend.
            var start = new DateOnly(goal.StartsOn.Year, goal.StartsOn.Month, 1).AddMonths(-1);
            days = (await reader.BalanceAsync(goal.UserId, goal.SourceRef!.Value, start, today, ct))?.Values ?? [];
        }

        return [.. days.Where(d => d.Day >= from && d.Day <= to).Select(d => GoalEntryDto.FromFinances(goal.Id, d.Day, d.Value))];
    }

    /// <summary>
    /// GO-10: the link a new goal stores, checked against what the user can follow now; the currency of a balance is
    /// the account's. Null when the source is not one of the user's or cannot be read.
    /// </summary>
    public async Task<GoalSourceLink?> ResolveAsync(Guid userId, GoalSource source, Guid? sourceRef, string? currency, DateOnly today, CancellationToken ct)
    {
        if (source == GoalSource.Manual) return GoalSourceLink.Manual;
        if (!await CanReadAsync(userId, source, ct)) return null;

        var options = await reader.OptionsAsync(userId, today, ct);
        if (source == GoalSource.Budget)
            return options.Budgets.Any(b => b.CategoryId == sourceRef && b.Currency == currency) ? new GoalSourceLink(source, sourceRef, currency) : null;
        if (source == GoalSource.Contributions)
            return currency is not null && options.Currencies.Contains(currency) ? new GoalSourceLink(source, null, currency) : null;
        return options.Accounts.FirstOrDefault(a => a.Id == sourceRef) is { } account ? new GoalSourceLink(source, account.Id, account.Currency) : null;
    }

    /// <summary>The form's options, each source left empty when it cannot be read.</summary>
    public async Task<GoalSourceOptions> OptionsAsync(Guid userId, DateOnly today, CancellationToken ct)
    {
        var budgets = await CanReadAsync(userId, GoalSource.Budget, ct);
        var contributions = await CanReadAsync(userId, GoalSource.Contributions, ct);
        var balance = await CanReadAsync(userId, GoalSource.Balance, ct);
        if (!budgets && !contributions && !balance) return new GoalSourceOptions([], [], []);

        var options = await reader.OptionsAsync(userId, today, ct);
        return new GoalSourceOptions(budgets ? options.Budgets : [], balance ? options.Accounts : [], contributions ? options.Currencies : []);
    }
}
