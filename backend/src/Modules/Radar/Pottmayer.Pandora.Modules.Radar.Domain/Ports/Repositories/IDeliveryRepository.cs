using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;

public interface IDeliveryRepository : IStandardRepository<Delivery, Guid>
{
    /// <summary>When the radar last sent this kind, empty runs included.</summary>
    Task<DateTimeOffset?> LastSentAtAsync(Guid radarId, string kind, CancellationToken ct = default);
}
