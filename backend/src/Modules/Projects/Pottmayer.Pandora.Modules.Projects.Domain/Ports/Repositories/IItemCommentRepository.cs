using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

public interface IItemCommentRepository : IStandardRepository<ItemComment, Guid>
{
    Task<IReadOnlyList<ItemComment>> ListForItemAsync(Guid itemId, CancellationToken ct = default);

    Task<ItemComment?> FindForItemAsync(Guid itemId, Guid id, CancellationToken ct = default);
}
