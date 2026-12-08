using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

public interface IDashboardRepository : IStandardRepository<Dashboard, Guid>
{
    /// <summary>The user's dashboards in the project plus the ones others shared, by name.</summary>
    Task<IReadOnlyList<Dashboard>> ListVisibleAsync(Guid projectId, Guid userId, CancellationToken ct = default);

    /// <summary>A dashboard of the project the user sees: their own or a shared one.</summary>
    Task<Dashboard?> FindVisibleAsync(Guid projectId, Guid userId, Guid id, CancellationToken ct = default);

    /// <summary>Whether the owner has another dashboard of that name in the project, ignoring case.</summary>
    Task<bool> NameTakenAsync(Guid projectId, Guid ownerId, string name, Guid? exceptId, CancellationToken ct = default);
}
