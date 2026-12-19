using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface IImportRepository : IStandardRepository<Import, Guid>
{
    Task<Import?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<Import>> ListForUserAsync(Guid userId, int take, CancellationToken ct = default);

    /// <summary>The oldest queued import of any user.</summary>
    Task<Import?> NextQueuedAsync(CancellationToken ct = default);

    /// <summary>Imports of any user still reading since before <paramref name="startedBefore"/>.</summary>
    Task<IReadOnlyList<Import>> ListStuckAsync(DateTimeOffset startedBefore, CancellationToken ct = default);
}
