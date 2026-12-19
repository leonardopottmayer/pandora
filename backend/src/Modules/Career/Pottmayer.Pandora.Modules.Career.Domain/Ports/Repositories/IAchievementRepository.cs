using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface IAchievementRepository : IStandardRepository<Achievement, Guid>
{
    Task<Achievement?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Newest first; the screen groups and filters them (one person's career is small).</summary>
    Task<IReadOnlyList<Achievement>> ListForUserAsync(Guid userId, CancellationToken ct = default);

    /// <summary>The log entries each achievement was written from.</summary>
    Task<ILookup<Guid, Guid>> SourcesAsync(IReadOnlyCollection<Guid> achievementIds, CancellationToken ct = default);

    /// <summary>Makes the achievement's sources exactly <paramref name="logEntryIds"/> (already checked to be the user's).</summary>
    Task ReplaceSourcesAsync(Guid achievementId, IReadOnlyCollection<Guid> logEntryIds, CancellationToken ct = default);
}
