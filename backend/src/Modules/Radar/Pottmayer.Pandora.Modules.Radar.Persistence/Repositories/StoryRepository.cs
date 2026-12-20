using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.Repositories;

public sealed class StoryRepository(IDataContextAccessor accessor) : StandardRepository<Story, Guid>(accessor), IStoryRepository
{
    public async Task<IReadOnlyList<Story>> ListRecentAsync(Guid radarId, DateTimeOffset since, int take, CancellationToken ct = default) =>
        await Queryable().Where(s => s.RadarId == radarId && s.LastSeenAt >= since).OrderByDescending(s => s.LastSeenAt).Take(take).ToListAsync(ct);
}
