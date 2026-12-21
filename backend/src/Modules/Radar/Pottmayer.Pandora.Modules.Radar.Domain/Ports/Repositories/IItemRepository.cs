using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;

public interface IItemRepository : IStandardRepository<Item, Guid>
{
    /// <summary>The user's items already stored among these URL hashes (§3.3 dedupe).</summary>
    Task<IReadOnlyList<Item>> ListByHashesAsync(Guid userId, IReadOnlyCollection<string> urlHashes, CancellationToken ct = default);

    /// <summary>Retention (§6): drops the full text of items fetched before then.</summary>
    Task<int> ClearContentAsync(DateTimeOffset before, CancellationToken ct = default);

    /// <summary>Retention (§6): deletes items fetched before then that no radar holds any more.</summary>
    Task<int> DeleteOrphansAsync(DateTimeOffset before, CancellationToken ct = default);
}
