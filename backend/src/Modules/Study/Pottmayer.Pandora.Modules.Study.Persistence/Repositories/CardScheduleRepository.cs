using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Persistence.Repositories;

public sealed class CardScheduleRepository(IDataContextAccessor accessor)
    : StandardRepository<CardSchedule, Guid>(accessor), ICardScheduleRepository
{
    public Task<CardSchedule?> FindAsync(Guid cardId, string schedulerKey, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(s => s.CardId == cardId && s.SchedulerKey == schedulerKey, ct);

    public async Task<IReadOnlyList<CardSchedule>> ListForCardsAsync(IReadOnlyCollection<Guid> cardIds, CancellationToken ct = default) =>
        await Queryable().Where(s => cardIds.Contains(s.CardId)).ToListAsync(ct);
}
