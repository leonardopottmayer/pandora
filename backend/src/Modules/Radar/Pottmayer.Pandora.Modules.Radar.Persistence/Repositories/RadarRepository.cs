using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.Repositories;

public sealed class RadarRepository(IDataContextAccessor accessor) : StandardRepository<UserRadar, Guid>(accessor), IRadarRepository
{
    public Task<UserRadar?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId && r.ArchivedAt == null, ct);

    public async Task<IReadOnlyList<UserRadar>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Queryable().Where(r => r.UserId == userId && r.ArchivedAt == null).OrderBy(r => r.Position).ThenBy(r => r.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<UserRadar>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        await Queryable().Where(r => ids.Contains(r.Id)).ToListAsync(ct);

    public async Task<IReadOnlyList<UserRadar>> ListDeliveringAsync(CancellationToken ct = default) =>
        await Queryable().Where(r => r.ArchivedAt == null && (r.DigestFrequency != DigestFrequency.Off || r.Briefing)).ToListAsync(ct);
}
