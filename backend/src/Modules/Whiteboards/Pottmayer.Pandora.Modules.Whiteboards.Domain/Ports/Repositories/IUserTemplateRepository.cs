using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

public interface IUserTemplateRepository : IStandardRepository<UserTemplate, Guid>
{
    Task<UserTemplate?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>The user's templates, the last edited first.</summary>
    Task<IReadOnlyList<UserTemplate>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
