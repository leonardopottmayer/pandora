using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

public interface IItemAttachmentRepository : IStandardRepository<ItemAttachment, Guid>
{
    Task<IReadOnlyList<ItemAttachment>> ListForItemAsync(Guid itemId, CancellationToken ct = default);

    Task<ItemAttachment?> FindForItemAsync(Guid itemId, Guid id, CancellationToken ct = default);

    /// <summary>The items that show these files of the uploader's library: what the library lists as "used in".</summary>
    Task<IReadOnlyList<(Guid FileId, string ProjectKey, int ItemNumber, string ItemTitle)>> UsagesOfLibraryFilesAsync(
        Guid uploaderId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default);
}
