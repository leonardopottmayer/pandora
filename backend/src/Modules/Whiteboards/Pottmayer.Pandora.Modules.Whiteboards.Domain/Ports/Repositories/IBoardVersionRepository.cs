using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

public interface IBoardVersionRepository : IStandardRepository<BoardVersion, Guid>
{
    /// <summary>When the board's newest version was kept; null when it has none.</summary>
    Task<DateTimeOffset?> NewestAtAsync(Guid boardId, CancellationToken ct = default);

    /// <summary>Keeps the board's current document as a named version and returns its number.</summary>
    Task<long> KeepNamedAsync(Guid boardId, string name, DateTimeOffset at, CancellationToken ct = default);

    /// <summary>Deletes the unnamed versions past the <see cref="BoardVersion.Kept"/> newest.</summary>
    Task PruneAsync(Guid boardId, CancellationToken ct = default);

    /// <summary>Up to <paramref name="take"/> versions newest first, below <paramref name="before"/>; no documents.</summary>
    Task<IReadOnlyList<BoardVersionSummary>> ListAsync(Guid boardId, long? before, int take, CancellationToken ct = default);

    Task<BoardVersion?> FindAsync(Guid boardId, long number, CancellationToken ct = default);

    /// <summary>Sets or clears a version's name; false when there is no such version.</summary>
    Task<bool> RenameAsync(Guid boardId, long number, string? name, CancellationToken ct = default);
}
