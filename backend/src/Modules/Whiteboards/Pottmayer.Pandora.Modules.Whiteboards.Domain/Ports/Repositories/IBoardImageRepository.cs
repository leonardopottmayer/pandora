using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

public interface IBoardImageRepository : IStandardRepository<BoardImage, Guid>
{
    /// <summary>The user's image; null when it is someone else's or does not exist.</summary>
    Task<BoardImage?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>The user's images among these ids; others are left out.</summary>
    Task<IReadOnlyList<BoardImage>> ListForUserAsync(IReadOnlyCollection<Guid> ids, Guid userId, CancellationToken ct = default);
}
