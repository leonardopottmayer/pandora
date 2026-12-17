using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Ports.Services;

/// <summary>
/// One market data API (brapi, CoinGecko, PTAX, the Central Bank's SGS). Trading one API for another is a new
/// implementation. Failures (network, unknown symbol, quota) throw; the caller logs them and keeps the last value.
/// </summary>
public interface IMarketPriceSource
{
    MarketSource Source { get; }

    /// <summary>
    /// Quotes for <paramref name="symbol"/> between two dates, in <paramref name="currency"/> where the source
    /// needs it (a coin's price). A price source returns its latest quote; an index source the whole range.
    /// </summary>
    Task<IReadOnlyList<MarketQuote>> FetchAsync(string symbol, string? currency, DateOnly from, DateOnly to, CancellationToken ct = default);
}
