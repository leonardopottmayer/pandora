using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.Repositories;

public sealed class TopicRepository(IDataContextAccessor accessor) : StandardRepository<Topic, Guid>(accessor), ITopicRepository
{
    public Task<Topic?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);

    public async Task<IReadOnlyList<Topic>> ListForUserAsync(Guid userId, Guid? radarId, CancellationToken ct = default) =>
        await Queryable().Where(t => t.UserId == userId && (radarId == null || t.RadarId == radarId)).OrderBy(t => t.Query).ToListAsync(ct);

    public async Task<IReadOnlyList<Topic>> ListDueAsync(DateTimeOffset now, int take, CancellationToken ct = default)
    {
        var coarse = now.AddMinutes(-Topic.MinInterval);
        var candidates = await Queryable()
            .Where(t => t.Status != FetchStatus.Paused && (t.LastFetchedAt == null || t.LastFetchedAt <= coarse))
            .OrderBy(t => t.LastFetchedAt)
            .Take(take * 4)
            .ToListAsync(ct);
        return [.. candidates.Where(t => t.IsDue(now)).Take(take)];
    }
}
