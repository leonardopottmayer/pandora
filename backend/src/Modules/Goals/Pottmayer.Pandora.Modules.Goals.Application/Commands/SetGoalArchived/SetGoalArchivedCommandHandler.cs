using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.Errors;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.SetGoalArchived;

public sealed class SetGoalArchivedCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<SetGoalArchivedCommand, GoalDto>
{
    protected override async Task<Result<GoalDto>> HandleAsync(SetGoalArchivedCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(GoalsModule.DatabaseKey, async (ctx, token) =>
        {
            var goals = ctx.AcquireRepository<IGoalRepository>();
            var goal = await goals.FindForUserAsync(input.GoalId, input.UserId, token);
            if (goal is null) return Result<Goal>.Failure([GoalErrors.NotFound]);
            goal.SetArchived(input.Archived, timeProvider);
            await goals.UpdateAsync(goal, token);
            return Result<Goal>.Success(goal);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(GoalDto.From(result.Value!));
    }
}
