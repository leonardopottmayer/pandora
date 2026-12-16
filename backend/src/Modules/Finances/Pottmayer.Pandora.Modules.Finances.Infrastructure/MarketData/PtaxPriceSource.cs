using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Finances.Infrastructure.MarketData;

/// <summary>
/// A currency against the real from the Central Bank's PTAX (Olinda): the selling rate of the latest closing
/// bulletin. Intraday bulletins are ignored, so before the close the previous day's rate stands.
/// </summary>
public sealed class PtaxPriceSource(HttpClient http) : IMarketPriceSource
{
    public MarketSource Source => MarketSource.Ptax;

    public async Task<IReadOnlyList<MarketQuote>> FetchAsync(string symbol, string? currency, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var url = "https://olinda.bcb.gov.br/olinda/servico/PTAX/versao/v1/odata/"
            + "CotacaoMoedaPeriodo(moeda=@moeda,dataInicial=@dataInicial,dataFinalCotacao=@dataFinalCotacao)"
            + $"?@moeda='{Uri.EscapeDataString(symbol)}'&@dataInicial='{from:MM-dd-yyyy}'&@dataFinalCotacao='{to:MM-dd-yyyy}'&$format=json";

        var body = await http.GetFromJsonAsync<Response>(url, ct);
        var closing = body?.Value?
            .Where(b => b.Kind == "Fechamento" && b.SellingRate is not null && b.At is not null)
            .MaxBy(b => b.At);
        if (closing is null) return [];

        var day = DateOnly.ParseExact(closing.At![..10], "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return [new MarketQuote(day, closing.SellingRate!.Value)];
    }

    private sealed record Response([property: JsonPropertyName("value")] List<Bulletin>? Value);

    private sealed record Bulletin(
        [property: JsonPropertyName("cotacaoVenda")] decimal? SellingRate,
        [property: JsonPropertyName("dataHoraCotacao")] string? At,
        [property: JsonPropertyName("tipoBoletim")] string? Kind);
}
