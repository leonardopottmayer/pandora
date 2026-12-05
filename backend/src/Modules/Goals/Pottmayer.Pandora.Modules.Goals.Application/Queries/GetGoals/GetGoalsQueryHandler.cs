using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Application.Services;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Goals.Application.Queries.GetGoals;

public sealed class GetGoalsQueryHandler(
    IUnitOfWorkFactory factory, GoalSourceFigures figures, Finances.Abstractions.Ports.IGoalSourceReader reader,
    IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : QueryHandlerBase<GetGoalsQuery, IReadOnlyList<GoalDto>>
{
    protected override async Task<Result<IReadOnlyList<GoalDto>>> HandleAsync(GetGoalsQuery request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var goals = await factory.ExecuteAsync(GoalsModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IGoalRepository>().ListForUserAsync(userId, request.Input.Archived, token),
            cancellationToken: ct);
        if (!goals.Any(g => g.HasSource)) return Ok([.. goals.Select(g => GoalDto.From(g))]);

        // G2: a goal with a source carries the budget's periods and whether the source can be read.
        var today = await timeZones.ResolveTodayAsync(userId, timeProvider.GetUtcNow(), ct);
        var options = new Lazy<Task<Finances.Abstractions.Ports.GoalSourceOptions>>(() => reader.OptionsAsync(userId, today, ct));
        var dtos = new List<GoalDto>(goals.Count);
        foreach (var goal in goals) dtos.Add(await figures.DescribeAsync(goal, today, options, ct));
        return Ok(dtos);
    }
}
