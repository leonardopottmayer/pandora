using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// What an item is checked against and described with in its history: the project's types, custom fields, iterations,
/// areas and releases. Loaded once, so a bulk edit checks many items with the same data.
/// </summary>
public sealed record ItemEditScope(
    Project Project, IReadOnlyList<ItemType> Types, IReadOnlyList<CustomField> Fields, IReadOnlyList<ItemTypeField> TypeFields,
    IReadOnlyList<Iteration> Iterations, IReadOnlyList<Area> Areas, IReadOnlyList<Release> Releases)
{
    public static async Task<ItemEditScope> LoadAsync(IDataContext ctx, Project project, CancellationToken ct)
    {
        var fields = ctx.AcquireRepository<ICustomFieldRepository>();
        return new ItemEditScope(
            project,
            await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, ct),
            await fields.ListForProjectAsync(project.Id, ct),
            await fields.ListTypeFieldsAsync(project.Id, ct),
            await ctx.AcquireRepository<IIterationRepository>().ListForProjectAsync(project.Id, ct),
            await ctx.AcquireRepository<IAreaRepository>().ListForProjectAsync(project.Id, ct),
            await ctx.AcquireRepository<IReleaseRepository>().ListForProjectAsync(project.Id, ct));
    }

    public string? AreaPath(Guid? areaId) => TreeNodes.PathOf(Areas, areaId);

    public string? ReleaseName(Guid? releaseId) => Releases.FirstOrDefault(r => r.Id == releaseId)?.Name;

    /// <summary>The item's fields as its history records them (<see cref="ItemChanges"/>).</summary>
    public IReadOnlyDictionary<string, string?> Snapshot(WorkItem item, string? parentKey) =>
        ItemChanges.Snapshot(item, Types, parentKey, Fields, TreeNodes.PathOf(Iterations, item.IterationId),
            AreaPath(item.AreaId), ReleaseName(item.ReleaseId));
}
