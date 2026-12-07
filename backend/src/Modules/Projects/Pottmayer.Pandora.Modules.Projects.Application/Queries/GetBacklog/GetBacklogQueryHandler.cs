using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBacklog;

public sealed class GetBacklogQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetBacklogQuery, BacklogDto>
{
    protected override async Task<Result<BacklogDto>> HandleAsync(GetBacklogQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<BacklogDto>.Failure([.. access.Errors]);
            var project = access.Value!;
            var levels = await ctx.AcquireRepository<IBacklogLevelRepository>().ListForProjectAsync(project.Id, token);
            if (levels.All(l => l.Id != input.LevelId)) return Result<BacklogDto>.Failure([ProcessErrors.LevelNotFound]);

            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            var categories = BoardEditor.Categories(types);
            var levelTypes = types.Where(t => t.BacklogLevelId == input.LevelId).Select(t => t.Id).ToList();
            var items = (await ctx.AcquireRepository<IBoardRepository>().ListItemsOfTypesAsync(project.Id, levelTypes, token))
                .Where(i => categories.GetValueOrDefault(i.StateId) is var c && c != StateCategory.Removed
                            && (input.ShowCompleted || c != StateCategory.Completed))
                .Where(i => input.WithoutIteration ? i.IterationId is null : input.IterationId is null || i.IterationId == input.IterationId)
                .ToList();
            var numbers = await ctx.AcquireRepository<IWorkItemRepository>().NumbersAsync(items.Select(i => i.ParentId).OfType<Guid>(), token);
            return Result<BacklogDto>.Success(new BacklogDto(input.LevelId, [.. items.Select(i => BacklogItemDto.From(i, project.Key, numbers))]));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
