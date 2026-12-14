using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;

public interface ITopicSourceRepository : IStandardRepository<TopicSource, Guid>
{
    Task<IReadOnlyList<TopicSource>> ListForTopicAsync(Guid topicId, CancellationToken ct = default);
}
