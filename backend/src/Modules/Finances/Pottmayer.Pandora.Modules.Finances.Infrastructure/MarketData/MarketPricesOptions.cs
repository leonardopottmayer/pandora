namespace Pottmayer.Pandora.Modules.Finances.Infrastructure.MarketData;

/// <summary>Keys for the market data APIs. Both are optional: without them the free limits are lower.</summary>
public sealed class MarketPricesOptions
{
    public const string SectionName = "Pandora:Finances:MarketPrices";

    /// <summary>brapi token (free account). Without it only PETR4, MGLU3, VALE3 and ITUB4 are answered.</summary>
    public string? BrapiToken { get; set; }

    /// <summary>CoinGecko Demo key, sent as <c>x-cg-demo-api-key</c>.</summary>
    public string? CoinGeckoApiKey { get; set; }
}
