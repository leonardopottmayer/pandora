using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Finances.Application.Services;

/// <summary>Builds the collections' DTOs with their totals, inside the caller's unit of work.</summary>
internal static class CollectionTotals
{
    public static async Task<IReadOnlyList<CollectionDto>> LoadAsync(
        IDataContext ctx, Guid userId, IReadOnlyList<Collection> collections, CancellationToken ct)
    {
        if (collections.Count == 0)
            return [];

        var ids = collections.Select(c => c.Id).ToList();
        var counts = await ctx.AcquireRepository<ICollectionTransactionRepository>().CountByCollectionsAsync(ids, ct);
        var sums = await ctx.AcquireRepository<ILedgerAnalyticsReader>().SumByCollectionAsync(userId, ids, ct);
        var roots = await LedgerAnalytics.LoadCategoryRootsAsync(ctx, userId, ct);
        var byCollection = sums.ToLookup(s => s.CollectionId);

        return [.. collections.Select(c => new CollectionDto(
            c.Id, c.Name, c.Color, counts.GetValueOrDefault(c.Id), Totals(byCollection[c.Id], roots)))];
    }

    private static IReadOnlyList<CollectionTotalDto> Totals(
        IEnumerable<CollectionSum> sums, IReadOnlyDictionary<Guid, Guid> roots) =>
        [.. sums
            .GroupBy(s => s.Currency, s => ChartRow.From(default, s.Kind, s.SystemCategoryId ?? s.UserCategoryId, roots, s.Amount))
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g =>
            {
                var spent = g.Sum(r => r.Spent);
                var earned = g.Sum(r => r.Earned);
                return new CollectionTotalDto(g.Key, spent, earned, earned - spent, LedgerAnalytics.SpentByCategory(g, opened: false));
            })];
}
