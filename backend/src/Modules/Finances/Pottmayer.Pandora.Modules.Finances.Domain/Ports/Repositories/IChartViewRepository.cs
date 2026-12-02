using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;

public interface IChartViewRepository : IStandardRepository<ChartView, Guid>
{
    Task<IReadOnlyList<ChartView>> GetAllForUserAsync(Guid userId, CancellationToken ct = default);

    Task<ChartView?> FindAsync(Guid userId, string cardKey, CancellationToken ct = default);
}
