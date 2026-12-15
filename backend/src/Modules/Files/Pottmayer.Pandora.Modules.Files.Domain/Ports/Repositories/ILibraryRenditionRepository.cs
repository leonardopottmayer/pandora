using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;

public interface ILibraryRenditionRepository : IStandardRepository<LibraryRendition, Guid>
{
    Task<LibraryRendition?> FindAsync(Guid fileId, string purpose, CancellationToken ct = default);

    Task<IReadOnlyList<LibraryRendition>> GetByFileAsync(Guid fileId, CancellationToken ct = default);

    /// <summary>Which of <paramref name="fileIds"/> have a rendition for <paramref name="purpose"/>.</summary>
    Task<IReadOnlySet<Guid>> WithPurposeAsync(IReadOnlyCollection<Guid> fileIds, string purpose, CancellationToken ct = default);
}
