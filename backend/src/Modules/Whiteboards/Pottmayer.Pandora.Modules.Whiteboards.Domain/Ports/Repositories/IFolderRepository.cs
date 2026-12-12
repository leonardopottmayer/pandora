using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

public interface IFolderRepository : IStandardRepository<Folder, Guid>
{
    /// <summary>Every folder of the user, by name; tracked, so a handler can change several in one go.</summary>
    Task<IReadOnlyList<Folder>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
