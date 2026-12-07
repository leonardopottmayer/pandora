using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteIteration;

public sealed class DeleteIterationCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<DeleteIterationCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteIterationCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await IterationEditor.RequireAsync(ctx, input.Key, input.UserId, input.IterationId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<bool>.Failure([.. loaded.Errors]);
            var (_, all, iteration) = loaded.Value;
            var subtree = IterationEditor.Subtree(all, iteration);

            var items = await ctx.AcquireRepository<IWorkItemRepository>().ListInIterationsAsync([.. subtree.Select(i => i.Id)], token);
            await IterationEditor.MoveItemsAsync(ctx, items, null, all, input.UserId, timeProvider, token);

            var repository = ctx.AcquireRepository<IIterationRepository>();
            foreach (var node in subtree.Reverse()) await repository.RemoveAsync(node, token);
            var siblings = IterationEditor.ChildrenOf(all, iteration.ParentId).Where(i => i.Id != iteration.Id).ToList();
            for (var i = 0; i < siblings.Count; i++) siblings[i].MoveTo(iteration.ParentId, i);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
