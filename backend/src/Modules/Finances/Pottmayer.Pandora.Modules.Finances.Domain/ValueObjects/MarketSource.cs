using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;

/// <summary>
/// Where market data comes from: <c>brapi</c> (B3 tickers), <c>coingecko</c> (coins), <c>ptax</c> (currencies
/// against the real) and <c>sgs</c> (the Central Bank's CDI and Selic series). An asset is quoted by one of the
/// first three; <c>sgs</c> feeds the fixed-income curve.
/// </summary>
public sealed class MarketSource : IDomainValue<MarketSource>
{
    public static readonly MarketSource Brapi = new("brapi");
    public static readonly MarketSource CoinGecko = new("coingecko");
    public static readonly MarketSource Ptax = new("ptax");
    public static readonly MarketSource Sgs = new("sgs");

    private static readonly Dictionary<string, MarketSource> All = new()
    {
        [Brapi.Value] = Brapi,
        [CoinGecko.Value] = CoinGecko,
        [Ptax.Value] = Ptax,
        [Sgs.Value] = Sgs
    };

    public string Value { get; }

    private MarketSource(string value) => Value = value;

    /// <summary>True for the sources an asset can be quoted by (not the index series).</summary>
    public bool QuotesAssets => this != Sgs;

    public static bool IsSupported(string? value) => value is not null && All.ContainsKey(value);

    public static MarketSource FromValue(string value) =>
        All.TryGetValue(value, out var item)
            ? item
            : throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown market source.");

    public override string ToString() => Value;
}
