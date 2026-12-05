using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;

/// <summary>Goals, always loaded with their targets.</summary>
public interface IGoalRepository : IStandardRepository<Goal, Guid>
{
    Task<Goal?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    Task<IReadOnlyList<Goal>> ListForUserAsync(Guid userId, bool archived, CancellationToken ct = default);

    /// <summary>Every user's active goals with reminder times (GO-15), for the sweep.</summary>
    Task<IReadOnlyList<Goal>> ListWithRemindersAsync(CancellationToken ct = default);
}
