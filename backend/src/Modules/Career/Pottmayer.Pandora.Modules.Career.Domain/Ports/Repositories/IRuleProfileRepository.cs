using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface IRuleProfileRepository : IStandardRepository<RuleProfile, Guid>
{
    Task<RuleProfile?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>By name.</summary>
    Task<IReadOnlyList<RuleProfile>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
