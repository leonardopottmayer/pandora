using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Goals.Application.Queries.GetGoals;

public sealed class GetGoalsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetGoalsQuery, IReadOnlyList<GoalDto>>
{
    protected override async Task<Result<IReadOnlyList<GoalDto>>> HandleAsync(GetGoalsQuery request, CancellationToken ct)
    {
        var goals = await factory.ExecuteAsync(GoalsModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IGoalRepository>().ListForUserAsync(request.Input.UserId, request.Input.Archived, token),
            cancellationToken: ct);
        return Ok([.. goals.Select(GoalDto.From)]);
    }
}
