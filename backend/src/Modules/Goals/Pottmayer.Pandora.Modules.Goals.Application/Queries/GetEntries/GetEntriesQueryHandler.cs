using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Application.Services;
using Pottmayer.Pandora.Modules.Goals.Domain.Errors;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Goals.Application.Queries.GetEntries;

public sealed class GetEntriesQueryHandler(
    IUnitOfWorkFactory factory, GoalSourceFigures figures, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : QueryHandlerBase<GetEntriesQuery, IReadOnlyList<GoalEntryDto>>
{
    // A yearly goal's history (five years on the chart) is the longest anything asks for.
    private const int MaxDays = 366 * 6;

    protected override async Task<Result<IReadOnlyList<GoalEntryDto>>> HandleAsync(GetEntriesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.To < input.From || input.To.DayNumber - input.From.DayNumber > MaxDays) return Fail(GoalErrors.InvalidRange);

        var (entries, sourced) = await factory.ExecuteAsync(GoalsModule.DatabaseKey, async (ctx, token) =>
        {
            var entries = await ctx.AcquireRepository<IGoalEntryRepository>().ListAsync(input.UserId, input.From, input.To, input.GoalId, token);
            var goals = ctx.AcquireRepository<IGoalRepository>();
            var scope = input.GoalId is { } id
                ? (await goals.FindForUserAsync(id, input.UserId, token)) is { } one ? [one] : []
                : await goals.ListForUserAsync(input.UserId, archived: false, token);
            return (entries, scope.Where(g => g.HasSource).ToList());
        }, cancellationToken: ct);

        var result = entries.Select(GoalEntryDto.From).ToList();
        if (sourced.Count == 0) return Ok(result);

        // G2: a goal with a source has its Finances figures as entries (GO-11 to GO-13).
        var today = await timeZones.ResolveTodayAsync(input.UserId, timeProvider.GetUtcNow(), ct);
        foreach (var goal in sourced) result.AddRange(await figures.EntriesAsync(goal, input.From, input.To, today, ct));
        return Ok(result);
    }
}
