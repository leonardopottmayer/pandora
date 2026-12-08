using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

public interface IItemAttachmentRepository : IStandardRepository<ItemAttachment, Guid>
{
    Task<IReadOnlyList<ItemAttachment>> ListForItemAsync(Guid itemId, CancellationToken ct = default);

    Task<ItemAttachment?> FindForItemAsync(Guid itemId, Guid id, CancellationToken ct = default);

    /// <summary>The storage keys of every attachment in a project, to delete the bytes with it.</summary>
    Task<IReadOnlyList<string>> StorageKeysOfProjectAsync(Guid projectId, CancellationToken ct = default);
}
