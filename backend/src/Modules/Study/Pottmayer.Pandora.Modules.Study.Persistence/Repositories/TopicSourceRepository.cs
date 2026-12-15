using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Persistence.Repositories;

public sealed class TopicSourceRepository(IDataContextAccessor accessor)
    : StandardRepository<TopicSource, Guid>(accessor), ITopicSourceRepository
{
    public async Task<IReadOnlyList<TopicSource>> ListForTopicAsync(Guid topicId, CancellationToken ct = default) =>
        await Queryable().Where(s => s.TopicId == topicId).OrderBy(s => s.CreatedAt).ToListAsync(ct);
}
