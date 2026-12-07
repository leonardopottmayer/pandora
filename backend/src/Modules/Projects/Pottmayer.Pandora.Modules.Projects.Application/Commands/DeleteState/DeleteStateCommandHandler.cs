using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteState;

public sealed class DeleteStateCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<DeleteStateCommand, ItemTypeDto>
{
    protected override async Task<Result<ItemTypeDto>> HandleAsync(DeleteStateCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await ProcessEditor.RequireTypeAsync(ctx, input.Key, input.UserId, input.TypeId, token);
            if (loaded.IsFailure) return Result<ItemTypeDto>.Failure([.. loaded.Errors]);
            var (project, types, type) = loaded.Value;
            var items = ctx.AcquireRepository<IWorkItemRepository>();
            var moving = await items.ListInStateAsync(input.StateId, token);
            if (type.CheckRemoveState(input.StateId, input.MoveTo, moving.Count > 0) is { } error)
                return Result<ItemTypeDto>.Failure([error]);

            var revisions = ctx.AcquireRepository<IItemRevisionRepository>();
            foreach (var item in moving)
            {
                // The parent does not change, so it stays out of the snapshots.
                var before = ItemChanges.Snapshot(item, types, null);
                item.MoveToState(type.FindState(input.MoveTo!.Value)!, timeProvider);
                item.BumpVersion();
                await items.UpdateAsync(item, token);
                var changes = ItemChanges.Diff(before, ItemChanges.Snapshot(item, types, null));
                await revisions.AddAsync(ItemRevision.Create(item.Id, input.UserId, changes, timeProvider), token);
            }
            type.RemoveState(input.StateId);
            return Result<ItemTypeDto>.Success(await ProcessEditor.ToDtoAsync(ctx, project.Id, type, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
