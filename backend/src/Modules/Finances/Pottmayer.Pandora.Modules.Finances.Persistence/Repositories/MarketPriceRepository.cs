using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.Repositories;

public sealed class MarketPriceRepository(IDataContextAccessor accessor)
    : StandardRepository<MarketPrice, Guid>(accessor), IMarketPriceRepository
{
    public Task<MarketPrice?> FindAsync(MarketSource source, string symbol, string? currency, DateOnly priceOn, CancellationToken ct = default)
        => Queryable().FirstOrDefaultAsync(p => p.Source == source && p.Symbol == symbol && p.Currency == currency && p.PriceOn == priceOn, ct);

    public Task<MarketPrice?> GetLatestAsync(MarketSource source, string symbol, string? currency, CancellationToken ct = default)
        => Queryable().Where(p => p.Source == source && p.Symbol == symbol && p.Currency == currency)
            .OrderByDescending(p => p.PriceOn).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<MarketPrice>> ListSeriesAsync(MarketSource source, string symbol, DateOnly from, CancellationToken ct = default)
        => await Queryable().Where(p => p.Source == source && p.Symbol == symbol && p.PriceOn >= from)
            .OrderBy(p => p.PriceOn).ToListAsync(ct);
}
