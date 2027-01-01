using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;

public interface ICollectionRepository : IStandardRepository<Collection, Guid>
{
    /// <summary>One collection owned by the user, or <c>null</c> (used for the 404-on-foreign-resource rule).</summary>
    Task<Collection?> FindByIdForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>All of the user's collections, newest first.</summary>
    Task<IReadOnlyList<Collection>> GetAllForUserAsync(Guid userId, CancellationToken ct = default);

    /// <summary>How many of these ids are collections of the user.</summary>
    Task<int> CountByIdsForUserAsync(IReadOnlyCollection<Guid> ids, Guid userId, CancellationToken ct = default);

    /// <summary>Whether the user already has a collection with this name (case-insensitive).</summary>
    Task<bool> ExistsWithNameAsync(Guid userId, string name, Guid? excludingId, CancellationToken ct = default);
}
