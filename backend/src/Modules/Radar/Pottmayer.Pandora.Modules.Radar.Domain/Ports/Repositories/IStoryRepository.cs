using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;

public interface IStoryRepository : IStandardRepository<Story, Guid>
{
    /// <summary>The radar's stories seen since then, latest first: what a new item may join (§4.4).</summary>
    Task<IReadOnlyList<Story>> ListRecentAsync(Guid radarId, DateTimeOffset since, int take, CancellationToken ct = default);
}
