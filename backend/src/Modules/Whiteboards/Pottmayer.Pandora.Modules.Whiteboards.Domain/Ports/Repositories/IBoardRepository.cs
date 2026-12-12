using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

public interface IBoardRepository : IStandardRepository<Board, Guid>
{
    Task<Board?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>The user's boards, active or archived, the last edited first.</summary>
    Task<IReadOnlyList<Board>> ListForUserAsync(Guid userId, bool archived, CancellationToken ct = default);

    /// <summary>Moves every board of the user in <paramref name="from"/> to <paramref name="to"/> (null: the root).</summary>
    Task MoveAllAsync(Guid userId, Guid from, Guid? to, CancellationToken ct = default);
}
