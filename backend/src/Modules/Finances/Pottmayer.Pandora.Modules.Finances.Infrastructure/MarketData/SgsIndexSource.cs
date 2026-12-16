using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Finances.Infrastructure.MarketData;

/// <summary>
/// The CDI (series 12) and Selic (series 11) daily rates, in percent per day, from the Central Bank's SGS.
/// The series only has business days, which is what the fixed-income curve counts.
/// </summary>
public sealed class SgsIndexSource(HttpClient http) : IMarketPriceSource
{
    private static readonly Dictionary<string, int> Series = new()
    {
        [MarketQuotes.CdiSymbol] = 12,
        [MarketQuotes.SelicSymbol] = 11
    };

    public MarketSource Source => MarketSource.Sgs;

    public async Task<IReadOnlyList<MarketQuote>> FetchAsync(string symbol, string? currency, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        if (!Series.TryGetValue(symbol, out var code)) return [];

        var url = $"https://api.bcb.gov.br/dados/serie/bcdata.sgs.{code}/dados?formato=json"
            + $"&dataInicial={from.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}&dataFinal={to.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}";

        var rows = await http.GetFromJsonAsync<List<Row>>(url, ct) ?? [];
        return [.. rows.Select(r => new MarketQuote(
            DateOnly.ParseExact(r.Date, "dd/MM/yyyy", CultureInfo.InvariantCulture),
            decimal.Parse(r.Value, NumberStyles.Number, CultureInfo.InvariantCulture)))];
    }

    private sealed record Row([property: JsonPropertyName("data")] string Date, [property: JsonPropertyName("valor")] string Value);
}
