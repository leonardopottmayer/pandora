using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;

public interface ITopicRepository : IStandardRepository<Topic, Guid>
{
    Task<Topic?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    Task<IReadOnlyList<Topic>> ListForUserAsync(Guid userId, Guid? radarId, CancellationToken ct = default);

    /// <summary>Topics whose interval passed, least recently fetched first.</summary>
    Task<IReadOnlyList<Topic>> ListDueAsync(DateTimeOffset now, int take, CancellationToken ct = default);
}
