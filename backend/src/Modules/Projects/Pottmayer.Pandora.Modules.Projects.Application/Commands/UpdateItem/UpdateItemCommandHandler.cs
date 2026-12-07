using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateItem;

public sealed class UpdateItemCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<UpdateItemCommand, WorkItemDto>
{

    protected override async Task<Result<WorkItemDto>> HandleAsync(UpdateItemCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<WorkItemDto>.Failure([.. access.Errors]);
            var (project, item) = access.Value;
            if (item.Version != input.Version) return Result<WorkItemDto>.Failure([ItemErrors.Stale]);

            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            // An item keeps a type that was disabled after it was created; only moving to a disabled type is refused.
            var resolved = ItemRules.Resolve(types, input.ItemTypeId, input.StateId, allowDisabled: input.ItemTypeId == item.ItemTypeId);
            if (resolved.IsFailure) return Result<WorkItemDto>.Failure([.. resolved.Errors]);
            var (type, state) = resolved.Value;
            if (await ItemRules.CheckParentAsync(ctx, project.Id, type, input.ParentId, item.Id, token) is { } parentError)
                return Result<WorkItemDto>.Failure([parentError]);

            IReadOnlyList<Iteration> iterations = item.IterationId is null && input.IterationId is null
                ? []
                : await ctx.AcquireRepository<IIterationRepository>().ListForProjectAsync(project.Id, token);
            if (IterationEditor.CheckItemIteration(iterations, item.IterationId, input.IterationId) is { } iterationError)
                return Result<WorkItemDto>.Failure([iterationError]);

            var fieldRepository = ctx.AcquireRepository<ICustomFieldRepository>();
            var fields = await fieldRepository.ListForProjectAsync(project.Id, token);
            var custom = await CustomValues.ApplyAsync(
                ctx, project.Id, type, fields, await fieldRepository.ListTypeFieldsAsync(project.Id, token), item.Custom, input.Custom, token);
            if (custom.IsFailure) return Result<WorkItemDto>.Failure([.. custom.Errors]);
            var reason = WorkflowRules.NextReason(item.StateId, state, input.Reason, item.Reason);
            if (WorkflowRules.CheckTransition(type, item.StateId, state, reason) is { } transitionError)
                return Result<WorkItemDto>.Failure([transitionError]);

            var items = ctx.AcquireRepository<IWorkItemRepository>();
            var numbers = await items.NumbersAsync(new[] { item.ParentId, input.ParentId }.OfType<Guid>(), token);
            string? KeyOf(Guid? id) => id is { } x && numbers.TryGetValue(x, out var n) ? $"{project.Key}-{n}" : null;

            var before = ItemChanges.Snapshot(item, types, KeyOf(item.ParentId), fields, IterationEditor.PathOf(iterations, item.IterationId));
            if (item.Edit(type.Id, input.ParentId, state, input.Fields, timeProvider) is { } error)
                return Result<WorkItemDto>.Failure([error]);
            item.SetReason(reason);
            item.SetCustom(custom.Value!);
            item.SetIteration(input.IterationId);
            var changes = ItemChanges.Diff(before, ItemChanges.Snapshot(
                item, types, KeyOf(item.ParentId), fields, IterationEditor.PathOf(iterations, item.IterationId)));

            if (changes.Count > 0)
            {
                item.BumpVersion();
                await items.UpdateAsync(item, token);
                await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(ItemRevision.Create(item.Id, input.UserId, changes, timeProvider), token);
            }

            return Result<WorkItemDto>.Success(WorkItemDto.From(item, project.Key, item.ParentId is { } p ? numbers[p] : null));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
