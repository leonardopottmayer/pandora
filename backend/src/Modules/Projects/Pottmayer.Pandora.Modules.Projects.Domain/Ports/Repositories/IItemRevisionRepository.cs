using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

public interface IItemRevisionRepository : IStandardRepository<ItemRevision, Guid>
{
    /// <summary>An item's revisions, newest first.</summary>
    Task<IReadOnlyList<ItemRevision>> ListForItemAsync(Guid itemId, CancellationToken ct = default);

    /// <summary>Every revision of the project's items, for queries that read the history.</summary>
    Task<IReadOnlyList<ItemRevision>> ListForProjectAsync(Guid projectId, CancellationToken ct = default);
}
