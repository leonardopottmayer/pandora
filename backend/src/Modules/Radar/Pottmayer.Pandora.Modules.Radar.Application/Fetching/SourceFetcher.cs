using System.Text.Json;
using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Fetching;

/// <summary>
/// Fetches one source or topic (§3.3): the plugin call runs outside any transaction, then one unit of work stores the new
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
            var added = fresh.Count == 0 ? 0 : await LinkAsync(ctx, tracked.UserId, tracked.RadarId, tracked.Plugin, tracked.Id, null, tracked.Filters, fresh, token);

            tracked.RecordSuccess(result.State, now);
            await sources.UpdateAsync(tracked, token);
            return added;
        }, cancellationToken: ct);
    }

    /// <summary>
    /// Runs a topic's search in each of its plugins (R4) and returns how many items it added. One plugin failing does
    /// not fail the topic; all of them failing does.
    /// </summary>
    // ponytail: a partial failure is only logged; show it per plugin if users need to see which search broke.
    public async Task<int> FetchAsync(Topic topic, CancellationToken ct)
    {
        var states = ReadStates(topic.FetchState);
        var found = new List<(string Plugin, IReadOnlyList<FetchedItem> Items)>();
        var errors = new List<string>();
        foreach (var key in topic.Plugins)
        {
            if (plugins.Find(key) is not { CanSearch: true } plugin)
            {
                errors.Add($"{key}: cannot search.");
                continue;
            }
            try
            {
                var result = await plugin.SearchAsync(topic.Query, topic.Language, states.GetValueOrDefault(key), ct);
                states[key] = result.State;
                found.Add((key, result.Items));
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                logger.LogInformation(ex, "Radar topic {TopicId} failed to search {Plugin}.", topic.Id, key);
                errors.Add($"{key}: {ex.Message}");
            }
        }

        return await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var topics = ctx.AcquireRepository<ITopicRepository>();
            var tracked = await topics.GetByIdAsync(topic.Id, token);
            if (tracked is null) return 0;

            var now = timeProvider.GetUtcNow();
            if (found.Count == 0)
            {
                tracked.RecordFailure(string.Join(" ", errors), now);
                await topics.UpdateAsync(tracked, token);
                return 0;
            }

            var cutoff = (tracked.FirstFetchedAt ?? now) - FirstFetchGrace;
            var firstFetch = tracked.FirstFetchedAt is null;
            var added = 0;
            foreach (var (plugin, items) in found)
            {
                var fresh = items.Where(i => i.PublishedAt is { } at ? at >= cutoff : !firstFetch).ToList();
                if (fresh.Count > 0) added += await LinkAsync(ctx, tracked.UserId, tracked.RadarId, plugin, null, tracked.Id, tracked.Filters, fresh, token);
            }
            tracked.RecordSuccess(JsonSerializer.Serialize(states), now);
            await topics.UpdateAsync(tracked, token);
            return added;
        }, cancellationToken: ct);
    }

    private static Dictionary<string, string?> ReadStates(string? json)
    {
        if (string.IsNullOrEmpty(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string?>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private async Task<int> LinkAsync(
        IDataContext ctx, Guid userId, Guid radarId, string plugin, Guid? sourceId, Guid? topicId, SourceFilters filters,
        IReadOnlyList<FetchedItem> fetched, CancellationToken ct)
    {
        var radar = await ctx.AcquireRepository<IRadarRepository>().GetByIdAsync(radarId, ct);
        if (radar is null || radar.ArchivedAt is not null) return 0;

        var items = ctx.AcquireRepository<IItemRepository>();
        var radarItems = ctx.AcquireRepository<IRadarItemRepository>();

        var byHash = fetched
            .Select(f => (Fetched: f, Url: CanonicalUrl.Normalize(f.Url)))
            .GroupBy(x => CanonicalUrl.Hash(x.Url))
            .ToDictionary(g => g.Key, g => g.First());
        var known = (await items.ListByHashesAsync(userId, byHash.Keys, ct)).ToDictionary(i => i.UrlHash);
        var inRadar = await radarItems.ItemIdsInRadarAsync(radar.Id, [.. known.Values.Select(i => i.Id)], ct);

        var added = 0;
        foreach (var (hash, (f, url)) in byHash)
        {
            if (!known.TryGetValue(hash, out var item))
            {
                item = Item.Create(userId, plugin, url, hash, f, timeProvider);
                await items.AddAsync(item, ct);
            }
            else if (inRadar.Contains(item.Id)) continue;

            var reason = CheapFilter.Reason(item.Extra, item.SearchText, filters, radar.Blocked);
            var mustHave = UserRadar.FindWord(radar.MustHave, item.SearchText) is not null;
            await radarItems.AddAsync(RadarItem.Create(userId, radar.Id, item.Id, sourceId, topicId, reason, mustHave, timeProvider), ct);
            added++;
        }
        return added;
    }
}
