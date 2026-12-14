using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;

public interface ICardScheduleRepository : IStandardRepository<CardSchedule, Guid>
{
    Task<CardSchedule?> FindAsync(Guid cardId, string schedulerKey, CancellationToken ct = default);

    Task<IReadOnlyList<CardSchedule>> ListForCardsAsync(IReadOnlyCollection<Guid> cardIds, CancellationToken ct = default);
}
