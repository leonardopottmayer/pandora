using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Finances.Infrastructure.MarketData;

/// <summary>Coins from CoinGecko by their id (<c>bitcoin</c>), priced in the asset's currency.</summary>
public sealed class CoinGeckoPriceSource(HttpClient http, IOptions<MarketPricesOptions> options, TimeProvider timeProvider) : IMarketPriceSource
{
    private static readonly TimeZoneInfo MarketZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public MarketSource Source => MarketSource.CoinGecko;

    public async Task<IReadOnlyList<MarketQuote>> FetchAsync(string symbol, string? currency, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var vs = (currency ?? "BRL").ToLowerInvariant();
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"https://api.coingecko.com/api/v3/simple/price?ids={Uri.EscapeDataString(symbol)}&vs_currencies={vs}");
        if (options.Value.CoinGeckoApiKey is { Length: > 0 } key) request.Headers.Add("x-cg-demo-api-key", key);

        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, Dictionary<string, decimal>>>(ct);
        if (body?.GetValueOrDefault(symbol)?.GetValueOrDefault(vs) is not { } price) return [];

        // The simple price is "now"; it is stored on the market's day.
        return [new MarketQuote(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), MarketZone).DateTime), price)];
    }
}
