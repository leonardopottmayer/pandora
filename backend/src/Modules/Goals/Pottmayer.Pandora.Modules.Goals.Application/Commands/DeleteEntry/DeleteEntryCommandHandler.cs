using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Domain.Errors;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.DeleteEntry;

public sealed class DeleteEntryCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteEntryCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteEntryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(GoalsModule.DatabaseKey, async (ctx, token) =>
        {
            var entries = ctx.AcquireRepository<IGoalEntryRepository>();
            var entry = await entries.FindForUserAsync(input.EntryId, input.GoalId, input.UserId, token);
            if (entry is null) return Result<bool>.Failure([GoalErrors.EntryNotFound]);
            await entries.RemoveAsync(entry, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
    }
}
