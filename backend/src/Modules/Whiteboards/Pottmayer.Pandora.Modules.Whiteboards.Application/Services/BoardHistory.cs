using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Services;

/// <summary>When a save keeps the state it replaces in the board's history (W8 D1).</summary>
public static class BoardHistory
{
    /// <summary>The version a save from <paramref name="source"/> keeps now; null when none is due.</summary>
    public static async Task<VersionToKeep?> DueAsync(
        IBoardVersionRepository versions, Guid boardId, string source, DateTimeOffset now, CancellationToken ct) =>
        BoardVersionSource.ShouldKeep(source, await versions.NewestAtAsync(boardId, ct), now) ? new VersionToKeep(source) : null;
}
