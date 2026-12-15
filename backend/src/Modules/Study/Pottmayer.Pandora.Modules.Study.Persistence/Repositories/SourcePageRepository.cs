using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Persistence.Repositories;

public sealed class SourcePageRepository(IDataContextAccessor accessor)
    : StandardRepository<SourcePage, Guid>(accessor), ISourcePageRepository
{
    public async Task<IReadOnlyList<SourcePage>> ListForTopicAsync(Guid topicId, CancellationToken ct = default) =>
        await Queryable().Where(p => p.TopicId == topicId).ToListAsync(ct);
}
