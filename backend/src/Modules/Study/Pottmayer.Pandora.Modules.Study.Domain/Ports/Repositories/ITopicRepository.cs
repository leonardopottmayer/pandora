using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;

public interface ITopicRepository : IStandardRepository<Topic, Guid>
{
    Task<Topic?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Archived ones included; ordered by name.</summary>
    Task<IReadOnlyList<Topic>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
