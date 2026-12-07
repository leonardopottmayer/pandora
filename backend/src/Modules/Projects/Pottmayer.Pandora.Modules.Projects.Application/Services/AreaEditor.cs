using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>What the area use cases share: loading the project's tree with the user's role checked, and its DTOs.</summary>
public static class AreaEditor
{
    public const string HistoryField = "area";

    public static async Task<Result<(Project Project, IReadOnlyList<Area> All)>> LoadAsync(
        IDataContext ctx, string projectKey, Guid userId, ProjectRole role, CancellationToken ct)
    {
        var access = await ProjectAccess.RequireAsync(ctx, projectKey, userId, role, ct);
        if (access.IsFailure) return Result<(Project, IReadOnlyList<Area>)>.Failure([.. access.Errors]);
        var all = await ctx.AcquireRepository<IAreaRepository>().ListForProjectAsync(access.Value!.Id, ct);
        return Result<(Project, IReadOnlyList<Area>)>.Success((access.Value!, all));
    }

    public static async Task<Result<(Project Project, IReadOnlyList<Area> All, Area Area)>> RequireAsync(
        IDataContext ctx, string projectKey, Guid userId, Guid areaId, CancellationToken ct)
    {
        var loaded = await LoadAsync(ctx, projectKey, userId, ProjectRole.Admin, ct);
        if (loaded.IsFailure) return Result<(Project, IReadOnlyList<Area>, Area)>.Failure([.. loaded.Errors]);
        var (project, all) = loaded.Value;
        return all.FirstOrDefault(a => a.Id == areaId) is { } area
            ? Result<(Project, IReadOnlyList<Area>, Area)>.Success((project, all, area))
            : Result<(Project, IReadOnlyList<Area>, Area)>.Failure([AreaErrors.NotFound]);
    }

    public static IReadOnlyList<AreaDto> Tree(IReadOnlyList<Area> all) => [.. TreeNodes.ChildrenOf(all, null).Select(a => Node(all, a))];

    public static AreaDto Node(IReadOnlyList<Area> all, Area a) =>
        new(a.Id, a.ParentId, a.Name, a.Position, TreeNodes.PathOf(all, a.Id)!, [.. TreeNodes.ChildrenOf(all, a.Id).Select(c => Node(all, c))]);
}
