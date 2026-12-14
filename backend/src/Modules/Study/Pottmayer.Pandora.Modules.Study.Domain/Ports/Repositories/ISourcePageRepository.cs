using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;

public interface ISourcePageRepository : IStandardRepository<SourcePage, Guid>
{
    Task<IReadOnlyList<SourcePage>> ListForTopicAsync(Guid topicId, CancellationToken ct = default);
}
