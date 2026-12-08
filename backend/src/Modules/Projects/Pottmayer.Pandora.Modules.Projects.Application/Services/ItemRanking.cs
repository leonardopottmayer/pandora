using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// An item's new rank from its neighbours. With one neighbour, the other side is the next rank of the whole project,
/// so the item lands right next to it in any backlog or column that shows a subset of the project.
/// </summary>
public static class ItemRanking
{
    public static async Task<string> AppendAsync(IDataContext ctx, Guid projectId, CancellationToken ct) =>
        Rank.Between(await ctx.AcquireRepository<IWorkItemRepository>().LastRankAsync(projectId, ct), null);

    /// <param name="after">The item to go right after; its project must be the item's.</param>
    /// <param name="before">The item to go right before; its project must be the item's.</param>
    public static async Task<Result<string>> BetweenAsync(
        IDataContext ctx, WorkItem item, WorkItem? after, WorkItem? before, CancellationToken ct)
    {
        if (after is null && before is null) return Result<string>.Failure([ItemErrors.InvalidRankNeighbour]);
        if (new[] { after, before }.OfType<WorkItem>().Any(n => n.ProjectId != item.ProjectId || n.Id == item.Id))
            return Result<string>.Failure([ItemErrors.InvalidRankNeighbour]);

        var items = ctx.AcquireRepository<IWorkItemRepository>();
        var low = after?.Rank ?? await items.NeighbourRankAsync(item.ProjectId, before!.Rank, above: false, item.Id, ct);
        var high = before?.Rank ?? await items.NeighbourRankAsync(item.ProjectId, after!.Rank, above: true, item.Id, ct);
        // Neighbours out of order, or two items sharing a rank: there is no place between them.
        if (low is not null && high is not null && string.CompareOrdinal(low, high) >= 0)
            return Result<string>.Failure([ItemErrors.InvalidRankNeighbour]);
        try
        {
            return Result<string>.Success(Rank.Between(low, high));
        }
        catch (ArgumentException)
        {
            return Result<string>.Failure([ItemErrors.InvalidRankNeighbour]);
        }
    }
}
