using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

/// <summary>
/// A symbol's price, or an index's daily rate, at a date from one source (fin026). Market data shared by
/// every user: fetched once and read by each position that holds the symbol. Indices have no currency.
/// </summary>
public sealed class MarketPrice : AggregateRoot<Guid>
{
    public MarketSource Source { get; private set; } = MarketSource.Brapi;
    public string Symbol { get; private set; } = string.Empty;
    public string? Currency { get; private set; }
    public DateOnly PriceOn { get; private set; }
    public decimal Value { get; private set; }
    public DateTimeOffset FetchedAt { get; private set; }

    private MarketPrice() { }

    public static MarketPrice Create(MarketSource source, string symbol, string? currency, DateOnly priceOn, decimal value, TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            Source = source,
            Symbol = symbol,
            Currency = currency,
            PriceOn = priceOn,
            Value = value,
            FetchedAt = timeProvider.GetUtcNow()
        };

    /// <summary>A later fetch for the same day (the closing price after an intraday one).</summary>
    public void Refresh(decimal value, TimeProvider timeProvider)
    {
        Value = value;
        FetchedAt = timeProvider.GetUtcNow();
    }
}
