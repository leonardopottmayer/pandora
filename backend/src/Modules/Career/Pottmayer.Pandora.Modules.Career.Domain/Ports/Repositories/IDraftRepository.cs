using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface IDraftRepository : IStandardRepository<Draft, Guid>
{
    Task<Draft?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>The user's drafts, oldest first; only the pending ones unless <paramref name="importId"/> is given.</summary>
    Task<IReadOnlyList<Draft>> ListForUserAsync(Guid userId, Guid? importId, CancellationToken ct = default);
}
