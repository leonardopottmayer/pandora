using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Domain.Errors;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.DeleteGoal;

public sealed class DeleteGoalCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteGoalCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteGoalCommand request, CancellationToken ct)
    {
        var input = request.Input;
        // The entries and targets go with it through the foreign keys' ON DELETE CASCADE.
        return await factory.ExecuteAsync(GoalsModule.DatabaseKey, async (ctx, token) =>
        {
            var goals = ctx.AcquireRepository<IGoalRepository>();
            var goal = await goals.FindForUserAsync(input.GoalId, input.UserId, token);
            if (goal is null) return Result<bool>.Failure([GoalErrors.NotFound]);
            await goals.RemoveAsync(goal, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
    }
}
