using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;

public interface IMarketPriceRepository : IStandardRepository<MarketPrice, Guid>
{
    Task<MarketPrice?> FindAsync(MarketSource source, string symbol, string? currency, DateOnly priceOn, CancellationToken ct = default);

    /// <summary>The latest price of a symbol, if any.</summary>
    Task<MarketPrice?> GetLatestAsync(MarketSource source, string symbol, string? currency, CancellationToken ct = default);

    /// <summary>An index's rows from a date on, oldest first.</summary>
    Task<IReadOnlyList<MarketPrice>> ListSeriesAsync(MarketSource source, string symbol, DateOnly from, CancellationToken ct = default);
}
