using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Finances.Infrastructure.MarketData;

/// <summary>B3 tickers (stocks, FIIs, ETFs, BDRs) from brapi.dev: the latest price, about 30 minutes delayed.</summary>
public sealed class BrapiPriceSource(HttpClient http, IOptions<MarketPricesOptions> options) : IMarketPriceSource
{
    private static readonly TimeZoneInfo B3Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public MarketSource Source => MarketSource.Brapi;

    public async Task<IReadOnlyList<MarketQuote>> FetchAsync(string symbol, string? currency, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var url = $"https://brapi.dev/api/quote/{Uri.EscapeDataString(symbol)}";
        if (options.Value.BrapiToken is { Length: > 0 } token) url += $"?token={Uri.EscapeDataString(token)}";

        var body = await http.GetFromJsonAsync<Response>(url, ct);
        var quote = body?.Results?.FirstOrDefault();
        if (quote?.RegularMarketPrice is not { } price || quote.RegularMarketTime is not { } time) return [];

        return [new MarketQuote(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, B3Zone).DateTime), price)];
    }

    private sealed record Response([property: JsonPropertyName("results")] List<Quote>? Results);

    private sealed record Quote(
        [property: JsonPropertyName("regularMarketPrice")] decimal? RegularMarketPrice,
        [property: JsonPropertyName("regularMarketTime")] DateTimeOffset? RegularMarketTime);
}
