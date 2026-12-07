using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>What the link use cases share: the other item by its key, the history entry, and the item's link list.</summary>
public static class LinkEditor
{
    public const string HistoryField = "link";

    /// <summary>Another item of <paramref name="project"/> by its key.</summary>
    public static async Task<Result<WorkItem>> RequireTargetAsync(
        IDataContext ctx, Project project, WorkItem item, string? targetKey, CancellationToken ct)
    {
        var key = ItemKey.TryParse(targetKey);
        var target = key is not null && string.Equals(key.ProjectKey, project.Key, StringComparison.OrdinalIgnoreCase)
            ? await ctx.AcquireRepository<IWorkItemRepository>().FindByNumberAsync(project.Id, key.Number, ct)
            : null;
        if (target is null) return Result<WorkItem>.Failure([LinkErrors.InvalidTarget]);
        return target.Id == item.Id ? Result<WorkItem>.Failure([LinkErrors.Self]) : Result<WorkItem>.Success(target);
    }

    /// <summary>The history text of a link from <paramref name="item"/>'s side, such as <c>blocked by PAN-7</c>.</summary>
    public static string Describe(ItemLink link, WorkItem item, string projectKey, int otherNumber) =>
        $"{link.LabelFor(item.Id)} {projectKey}-{otherNumber}";

    public static async Task AddHistoryAsync(
        IDataContext ctx, WorkItem item, Guid userId, string? old, string? @new, TimeProvider timeProvider, CancellationToken ct) =>
        await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(
            ItemRevision.Create(item.Id, userId, [new FieldChange(HistoryField, old, @new)], timeProvider), ct);

    /// <summary><paramref name="links"/> (the item's, oldest first) read from the item's side.</summary>
    public static async Task<IReadOnlyList<ItemLinkDto>> ToDtosAsync(
        IDataContext ctx, Project project, WorkItem item, IReadOnlyList<ItemLink> links, CancellationToken ct)
    {
        var repository = ctx.AcquireRepository<IWorkItemRepository>();
        var others = (await repository.ListByIdsAsync([.. links.Select(l => l.OtherThan(item.Id))], ct)).ToDictionary(i => i.Id);
        return [.. links.Select(l =>
        {
            var other = others[l.OtherThan(item.Id)];
            return new ItemLinkDto(
                l.Kind, l.FromItemId == item.Id ? "outgoing" : "incoming", l.LabelFor(item.Id),
                new LinkedItemDto(other.Id, $"{project.Key}-{other.Number}", other.Title, other.ItemTypeId, other.StateId));
        })];
    }
}
