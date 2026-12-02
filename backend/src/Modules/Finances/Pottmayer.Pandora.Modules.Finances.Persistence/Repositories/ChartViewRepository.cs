using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.Repositories;

public sealed class ChartViewRepository(IDataContextAccessor accessor)
    : StandardRepository<ChartView, Guid>(accessor), IChartViewRepository
{
    public async Task<IReadOnlyList<ChartView>> GetAllForUserAsync(Guid userId, CancellationToken ct = default)
        => await Queryable().Where(v => v.UserId == userId).ToListAsync(ct);

    public Task<ChartView?> FindAsync(Guid userId, string cardKey, CancellationToken ct = default)
        => Queryable().FirstOrDefaultAsync(v => v.UserId == userId && v.CardKey == cardKey, ct);
}
