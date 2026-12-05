using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Services;
using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Goals.Domain.Services;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Goals.Application.Queries.GetToday;

public sealed class GetTodayQueryHandler(
    IUnitOfWorkFactory factory, GoalSourceFigures figures, IEffectiveTimeZoneResolver timeZones,
    IUserPreferencesReader preferences, TimeProvider timeProvider)
    : QueryHandlerBase<GetTodayQuery, IReadOnlyList<GoalTodayDto>>
{
    protected override async Task<Result<IReadOnlyList<GoalTodayDto>>> HandleAsync(GetTodayQuery request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var today = await timeZones.ResolveTodayAsync(userId, timeProvider.GetUtcNow(), ct);
        var weekStartsOn = (await preferences.GetAsync(userId, ct))?.WeekStartsOn ?? DayOfWeek.Monday;

        var (goals, manual) = await factory.ExecuteAsync(GoalsModule.DatabaseKey, async (ctx, token) =>
        {
            var all = (await ctx.AcquireRepository<IGoalRepository>().ListForUserAsync(userId, archived: false, token))
                .Where(g => g.StartsOn <= today && GoalProgress.CountsOn(g, today)).ToList();
            var entries = all.Count == 0 ? [] : await ctx.AcquireRepository<IGoalEntryRepository>()
                .ListAsync(userId, all.Min(g => GoalProgress.PeriodOf(g, today, weekStartsOn).From), today, null, token);
            return (all, entries);
        }, cancellationToken: ct);

        var result = new List<GoalTodayDto>(goals.Count);
        foreach (var goal in goals)
        {
            var (from, _) = GoalProgress.PeriodOf(goal, today, weekStartsOn);
            var described = await figures.DescribeAsync(goal, today, null, ct);
            if (described.SourceStatus != SourceStatus.Ok) continue;

            var values = goal.HasSource
                ? [.. (await figures.EntriesAsync(goal, from, today, today, ct)).Select(e => (e.OccurredOn, e.Value))]
                : GoalProgress.Chronological(manual.Where(e => e.GoalId == goal.Id && e.OccurredOn >= from));
            var target = described.Targets.Where(t => t.StartsOn <= today).MaxBy(t => t.StartsOn) ?? described.Targets.FirstOrDefault();

            result.Add(new GoalTodayDto(
                goal.Id, goal.Name, goal.Kind.Value, goal.Rule.Value, goal.Unit, goal.Currency,
                GoalProgress.Aggregate(goal.Kind, values), target is { Target: > 0 } t ? t.Target : null, target?.TargetMax));
        }

        return Ok(result);
    }
}
