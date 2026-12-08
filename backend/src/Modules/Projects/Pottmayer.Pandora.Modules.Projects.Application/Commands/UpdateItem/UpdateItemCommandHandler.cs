using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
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

            var scope = await ItemEditScope.LoadAsync(ctx, project, token);
            var edit = new ItemEdit(
                input.ItemTypeId, input.ParentId, input.StateId, input.Fields, input.Reason, input.Custom, input.IterationId,
                input.AreaId, input.ReleaseId);
            var checkedEdit = await ItemEditor.CheckAsync(ctx, scope, item, edit, token);
            if (checkedEdit.IsFailure) return Result<WorkItemDto>.Failure([.. checkedEdit.Errors]);

            var numbers = await ctx.AcquireRepository<IWorkItemRepository>().NumbersAsync(new[] { item.ParentId, input.ParentId }.OfType<Guid>(), token);
            string? KeyOf(Guid? id) => id is { } x && numbers.TryGetValue(x, out var n) ? $"{project.Key}-{n}" : null;

            var changes = ItemEditor.Apply(scope, checkedEdit.Value!, KeyOf, timeProvider);
            if (changes.Count > 0) await ItemEditor.SaveAsync(ctx, item, changes, input.UserId, timeProvider, token);

            return Result<WorkItemDto>.Success(WorkItemDto.From(item, project.Key, item.ParentId is { } p ? numbers[p] : null));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
