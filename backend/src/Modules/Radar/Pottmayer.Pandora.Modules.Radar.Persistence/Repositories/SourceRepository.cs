using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.Repositories;

public sealed class SourceRepository(IDataContextAccessor accessor) : StandardRepository<Source, Guid>(accessor), ISourceRepository
{
    public Task<Source?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId, ct);

    public async Task<IReadOnlyList<Source>> ListForUserAsync(Guid userId, Guid? radarId, CancellationToken ct = default) =>
        await Queryable().Where(s => s.UserId == userId && (radarId == null || s.RadarId == radarId)).OrderBy(s => s.Name).ToListAsync(ct);

    public async Task<bool> ExistsAsync(Guid radarId, string plugin, IReadOnlyDictionary<string, string> config, CancellationToken ct = default)
    {
        // A radar has few sources: compare the configs in memory rather than in jsonb.
        var configs = await Queryable().Where(s => s.RadarId == radarId && s.Plugin == plugin).Select(s => s.Config).ToListAsync(ct);
        return configs.Any(c => c.Count == config.Count && c.All(kv => config.TryGetValue(kv.Key, out var v) && v == kv.Value));
    }

    public async Task<IReadOnlyList<Source>> ListDueAsync(DateTimeOffset now, int take, CancellationToken ct = default)
    {
        // The interval is per row, so the cut-off is checked after a coarse filter on the shortest interval.
        var coarse = now.AddMinutes(-Source.MinInterval);
        var candidates = await Queryable()
            .Where(s => s.Status != FetchStatus.Paused && (s.LastFetchedAt == null || s.LastFetchedAt <= coarse))
            .OrderBy(s => s.LastFetchedAt)
            .Take(take * 4)
            .ToListAsync(ct);
        return [.. candidates.Where(s => s.IsDue(now)).Take(take)];
    }
}
