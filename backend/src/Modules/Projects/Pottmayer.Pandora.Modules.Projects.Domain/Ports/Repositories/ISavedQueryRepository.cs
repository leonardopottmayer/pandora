using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

public interface ISavedQueryRepository : IStandardRepository<SavedQuery, Guid>
{
    /// <summary>The user's queries in the project plus the ones others shared, by name.</summary>
    Task<IReadOnlyList<SavedQuery>> ListVisibleAsync(Guid projectId, Guid userId, CancellationToken ct = default);

    /// <summary>A query of the project the user sees: their own or a shared one.</summary>
    Task<SavedQuery?> FindVisibleAsync(Guid projectId, Guid userId, Guid id, CancellationToken ct = default);

    /// <summary>Whether the owner has another query of that name in the project, ignoring case.</summary>
    Task<bool> NameTakenAsync(Guid projectId, Guid ownerId, string name, Guid? exceptId, CancellationToken ct = default);
}
