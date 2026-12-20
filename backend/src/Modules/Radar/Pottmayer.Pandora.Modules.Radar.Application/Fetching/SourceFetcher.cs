using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Services;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Fetching;

/// <summary>
/// Fetches one source (§3.3): the plugin call runs outside any transaction, then one unit of work stores the new
/// items, links them to the radar through the cheap filter (§4.1) and records the outcome on the source.
/// </summary>
public sealed class SourceFetcher(IUnitOfWorkFactory factory, RadarPlugins plugins, TimeProvider timeProvider, ILogger<SourceFetcher> logger)
{
    /// <summary>
    /// Items published up to this long before the first fetch still come in, so a source just followed shows
    /// its latest posts instead of an empty feed, without pouring in its archive.
    /// </summary>
    // ponytail: fixed grace; make it per source if a plugin needs a longer window.
    public static readonly TimeSpan FirstFetchGrace = TimeSpan.FromDays(1);

    /// <summary>Fetches the source and returns how many items it added to its radar.</summary>
    public async Task<int> FetchAsync(Source source, CancellationToken ct)
    {
        FetchResult? result = null;
        string? error = null;
        if (plugins.Find(source.Plugin) is not { } plugin) error = $"Unknown plugin '{source.Plugin}'.";
        else
        {
            try
            {
                result = await plugin.FetchAsync(source.Config, source.FetchState, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                logger.LogInformation(ex, "Radar source {SourceId} ({Plugin}) failed to fetch.", source.Id, source.Plugin);
                error = ex.Message;
            }
        }

        return await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var sources = ctx.AcquireRepository<ISourceRepository>();
            var tracked = await sources.GetByIdAsync(source.Id, token);
            if (tracked is null) return 0; // Unfollowed while the plugin ran.

            var now = timeProvider.GetUtcNow();
            if (result is null)
            {
                tracked.RecordFailure(error ?? "Unknown error.", now);
                await sources.UpdateAsync(tracked, token);
                return 0;
            }

            var cutoff = (tracked.FirstFetchedAt ?? now) - FirstFetchGrace;
            var firstFetch = tracked.FirstFetchedAt is null;
            var fresh = result.Items.Where(i => i.PublishedAt is { } at ? at >= cutoff : !firstFetch).ToList();
            var added = fresh.Count == 0 ? 0 : await LinkAsync(ctx, tracked, fresh, now, token);

            tracked.RecordSuccess(result.State, now);
            await sources.UpdateAsync(tracked, token);
            return added;
        }, cancellationToken: ct);
    }

    private async Task<int> LinkAsync(IDataContext ctx, Source source, IReadOnlyList<FetchedItem> fetched, DateTimeOffset now, CancellationToken ct)
    {
        var radar = await ctx.AcquireRepository<IRadarRepository>().GetByIdAsync(source.RadarId, ct);
        if (radar is null || radar.ArchivedAt is not null) return 0;

        var items = ctx.AcquireRepository<IItemRepository>();
        var radarItems = ctx.AcquireRepository<IRadarItemRepository>();

        var byHash = fetched
            .Select(f => (Fetched: f, Url: CanonicalUrl.Normalize(f.Url)))
            .GroupBy(x => CanonicalUrl.Hash(x.Url))
            .ToDictionary(g => g.Key, g => g.First());
        var known = (await items.ListByHashesAsync(source.UserId, byHash.Keys, ct)).ToDictionary(i => i.UrlHash);
        var inRadar = await radarItems.ItemIdsInRadarAsync(radar.Id, [.. known.Values.Select(i => i.Id)], ct);

        var added = 0;
        foreach (var (hash, (f, url)) in byHash)
        {
            if (!known.TryGetValue(hash, out var item))
            {
                item = Item.Create(source.UserId, source.Plugin, url, hash, f, timeProvider);
                await items.AddAsync(item, ct);
            }
            else if (inRadar.Contains(item.Id)) continue;

            var reason = CheapFilter.Reason(item.Extra, item.SearchText, source.Filters, radar.Blocked);
            var mustHave = UserRadar.FindWord(radar.MustHave, item.SearchText) is not null;
            await radarItems.AddAsync(RadarItem.Create(source.UserId, radar.Id, item.Id, source.Id, null, reason, mustHave, timeProvider), ct);
            added++;
        }
        return added;
    }
}
