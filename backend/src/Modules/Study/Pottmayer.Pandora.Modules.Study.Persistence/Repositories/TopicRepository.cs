using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Persistence.Repositories;

public sealed class TopicRepository(IDataContextAccessor accessor)
    : StandardRepository<Topic, Guid>(accessor), ITopicRepository
{
    public Task<Topic?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);

    public async Task<IReadOnlyList<Topic>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Queryable().Where(t => t.UserId == userId).OrderBy(t => t.Name).ToListAsync(ct);
}
