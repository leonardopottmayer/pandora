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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateItem;

public sealed class CreateItemCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<CreateItemCommand, WorkItemDto>
{

    protected override async Task<Result<WorkItemDto>> HandleAsync(CreateItemCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.ProjectKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<WorkItemDto>.Failure([.. access.Errors]);
            var project = access.Value!;

            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            var resolved = ItemRules.Resolve(types, input.ItemTypeId, input.StateId, allowDisabled: false);
            if (resolved.IsFailure) return Result<WorkItemDto>.Failure([.. resolved.Errors]);
            var (type, state) = resolved.Value;
            if (await ItemRules.CheckParentAsync(ctx, project.Id, type, input.ParentId, null, token) is { } parentError)
                return Result<WorkItemDto>.Failure([parentError]);

            IReadOnlyList<Iteration> iterations = input.IterationId is null
                ? []
                : await ctx.AcquireRepository<IIterationRepository>().ListForProjectAsync(project.Id, token);
            if (IterationEditor.CheckItemIteration(iterations, null, input.IterationId) is { } iterationError)
                return Result<WorkItemDto>.Failure([iterationError]);
            IReadOnlyList<Area> areas = input.AreaId is null ? [] : await ctx.AcquireRepository<IAreaRepository>().ListForProjectAsync(project.Id, token);
            if (input.AreaId is { } areaId && areas.All(a => a.Id != areaId)) return Result<WorkItemDto>.Failure([AreaErrors.NotFound]);
            var release = input.ReleaseId is { } releaseId
                ? (await ctx.AcquireRepository<IReleaseRepository>().ListForProjectAsync(project.Id, token)).FirstOrDefault(r => r.Id == releaseId)
                : null;
            if (input.ReleaseId is not null && release is null) return Result<WorkItemDto>.Failure([ReleaseErrors.NotFound]);

            var fieldRepository = ctx.AcquireRepository<ICustomFieldRepository>();
            var fields = await fieldRepository.ListForProjectAsync(project.Id, token);
            var custom = await CustomValues.ApplyAsync(
                ctx, project.Id, type, fields, await fieldRepository.ListTypeFieldsAsync(project.Id, token), null, input.Custom, token);
            if (custom.IsFailure) return Result<WorkItemDto>.Failure([.. custom.Errors]);
            if (WorkflowRules.CheckTransition(type, null, state, input.Reason) is { } transitionError)
                return Result<WorkItemDto>.Failure([transitionError]);
            // A new item's description starts from its type's template when none was given.
            var itemFields = input.Fields.Description is null && type.DescriptionTemplate is { } template
                ? input.Fields with { Description = template }
                : input.Fields;

            var items = ctx.AcquireRepository<IWorkItemRepository>();
            var number = await ctx.AcquireRepository<IProjectRepository>().NextItemNumberAsync(project.Id, token);
            var created = WorkItem.Create(project.Id, number, type.Id, input.ParentId, state, itemFields, input.UserId, timeProvider);
            if (created.IsFailure) return Result<WorkItemDto>.Failure([.. created.Errors]);
            var item = created.Value!;
            item.SetReason(input.Reason);
            item.SetCustom(custom.Value!);
            item.SetRank(await ItemRanking.AppendAsync(ctx, project.Id, token));
            item.SetIteration(input.IterationId);
            item.SetArea(input.AreaId);
            item.SetRelease(input.ReleaseId);
            await items.AddAsync(item, token);

            var parentNumber = input.ParentId is { } pid ? (await items.NumbersAsync([pid], token))[pid] : (int?)null;
            var parentKey = parentNumber is { } n ? $"{project.Key}-{n}" : null;
            var changes = ItemChanges.Diff(null, ItemChanges.Snapshot(
                item, types, parentKey, fields, TreeNodes.PathOf(iterations, item.IterationId), TreeNodes.PathOf(areas, item.AreaId),
                release?.Name));
            await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(ItemRevision.Create(item.Id, input.UserId, changes, timeProvider), token);

            return Result<WorkItemDto>.Success(WorkItemDto.From(item, project.Key, parentNumber));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
