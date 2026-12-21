using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;

public interface ISourceRepository : IStandardRepository<Source, Guid>
{
    Task<Source?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    Task<IReadOnlyList<Source>> ListForUserAsync(Guid userId, Guid? radarId, CancellationToken ct = default);

    Task<bool> ExistsAsync(Guid radarId, string plugin, IReadOnlyDictionary<string, string> config, CancellationToken ct = default);

    /// <summary>Every user's sources not paused whose interval has passed, oldest fetch first (§3.3).</summary>
    Task<IReadOnlyList<Source>> ListDueAsync(DateTimeOffset now, int take, CancellationToken ct = default);
}
