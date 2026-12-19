using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface ICredentialRepository : IStandardRepository<Credential, Guid>
{
    Task<Credential?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>By kind, then newest first.</summary>
    Task<IReadOnlyList<Credential>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
