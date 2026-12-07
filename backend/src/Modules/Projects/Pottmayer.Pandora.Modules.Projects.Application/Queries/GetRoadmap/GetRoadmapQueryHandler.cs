using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetRoadmap;

public sealed class GetRoadmapQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetRoadmapQuery, RoadmapDto>
{
    protected override async Task<Result<RoadmapDto>> HandleAsync(GetRoadmapQuery request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.From is { } from && input.To is { } to && from > to) return Fail([ReportErrors.InvalidRange]);
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<RoadmapDto>.Failure([.. access.Errors]);
            var project = access.Value!;

            var levels = (await ctx.AcquireRepository<IBacklogLevelRepository>().ListForProjectAsync(project.Id, token)).OrderBy(l => l.Position).ToList();
            var level = input.LevelId is { } id
                ? levels.FirstOrDefault(l => l.Id == id)
                : levels.FirstOrDefault(l => l.Kind == LevelKind.Portfolio) ?? levels.FirstOrDefault();
            if (level is null) return Result<RoadmapDto>.Failure([ProcessErrors.LevelNotFound]);

            var types = (await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token))
                .Where(t => t.BacklogLevelId == level.Id).ToDictionary(t => t.Id);
            var repository = ctx.AcquireRepository<IWorkItemRepository>();
            var items = (await repository.ListAsync(project.Id, null, null, token))
                .Where(i => types.ContainsKey(i.ItemTypeId))
                .Select(i => (Item: i, Category: types[i.ItemTypeId].FindState(i.StateId)?.Category ?? StateCategory.Proposed))
                .Where(x => x.Category != StateCategory.Removed)
                .Select(x => new RoadmapItemDto(
                    x.Item.Id, $"{project.Key}-{x.Item.Number}", x.Item.Title, x.Item.ItemTypeId, x.Item.StateId, x.Category.Value,
                    x.Item.StartDate, x.Item.TargetDate ?? x.Item.DueDate, x.Item.ReleaseId, x.Item.ParentId))
                .Where(i => Overlaps(i, input.From, input.To))
                .OrderBy(i => i.StartDate ?? i.EndDate ?? DateOnly.MaxValue).ThenBy(i => i.Key)
                .ToList();

            var shown = items.Select(i => i.Id).ToHashSet();
            var dependencies = (await repository.ListProjectLinksAsync(project.Id, token))
                .Where(l => l.Kind == ItemLink.Predecessor && shown.Contains(l.FromItemId) && shown.Contains(l.ToItemId))
                .Select(l => new RoadmapDependencyDto(l.FromItemId, l.ToItemId))
                .ToList();
            var releases = (await ctx.AcquireRepository<IReleaseRepository>().ListForProjectAsync(project.Id, token))
                .Where(r => r.State != Release.Archived)
                .OrderBy(r => r.TargetDate ?? DateOnly.MaxValue).ThenBy(r => r.Name)
                .Select(r => new RoadmapReleaseDto(r.Id, r.Name, r.TargetDate, r.State))
                .ToList();

            return Result<RoadmapDto>.Success(new RoadmapDto(level.Id, items, dependencies, releases));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }

    /// <summary>A bar overlaps the range; an item without dates always shows (the screen lists it apart).</summary>
    private static bool Overlaps(RoadmapItemDto item, DateOnly? from, DateOnly? to)
    {
        var start = item.StartDate ?? item.EndDate;
        var end = item.EndDate ?? item.StartDate;
        if (start is null) return true;
        return (from is null || end >= from) && (to is null || start <= to);
    }
}
