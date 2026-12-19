using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface IProfileRepository : IStandardRepository<Profile, Guid>
{
    Task<Profile?> FindForUserAsync(Guid userId, CancellationToken ct = default);
}
