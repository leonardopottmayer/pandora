using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.Repositories;

public sealed class DeliveryRepository(IDataContextAccessor accessor) : StandardRepository<Delivery, Guid>(accessor), IDeliveryRepository
{
    public Task<DateTimeOffset?> LastSentAtAsync(Guid radarId, string kind, CancellationToken ct = default) =>
        Queryable().Where(d => d.RadarId == radarId && d.Kind == kind).MaxAsync(d => (DateTimeOffset?)d.SentAt, ct);
}
