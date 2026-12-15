using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;

public interface ILibraryFolderRepository : IStandardRepository<LibraryFolder, Guid>
{
    Task<LibraryFolder?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    Task<LibraryFolder?> FindModuleFolderAsync(Guid userId, string module, CancellationToken ct = default);

    Task<IReadOnlyList<LibraryFolder>> GetForUserAsync(Guid userId, CancellationToken ct = default);
}
