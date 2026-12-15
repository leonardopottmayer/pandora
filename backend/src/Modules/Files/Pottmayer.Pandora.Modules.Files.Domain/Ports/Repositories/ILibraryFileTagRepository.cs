using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;

public interface ILibraryFileTagRepository : IStandardRepository<LibraryFileTag, Guid>
{
    /// <summary>The tag ids of each of <paramref name="fileIds"/>.</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetByFilesAsync(IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default);

    /// <summary>Makes <paramref name="tagIds"/> the file's tags, adding and removing links as needed.</summary>
    Task SetAsync(Guid fileId, IReadOnlyCollection<Guid> tagIds, CancellationToken ct = default);
}
