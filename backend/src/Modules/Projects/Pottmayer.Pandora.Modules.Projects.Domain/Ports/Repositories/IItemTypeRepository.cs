using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

/// <summary>Item types, always loaded with their states.</summary>
public interface IItemTypeRepository : IStandardRepository<ItemType, Guid>
{
    Task<IReadOnlyList<ItemType>> ListForProjectAsync(Guid projectId, CancellationToken ct = default);
}
