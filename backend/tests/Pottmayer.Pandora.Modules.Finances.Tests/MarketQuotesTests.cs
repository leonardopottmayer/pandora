using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Finances.Infrastructure.MarketData;
using Pottmayer.Pandora.Modules.Finances.Tests.Fakes;
using Xunit;

namespace Pottmayer.Pandora.Modules.Finances.Tests;

public sealed class MarketQuotesTests
{
    private static readonly FixedTimeProvider Time = new(new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.Zero));
    private static readonly DateOnly Day = new(2026, 11, 23); // a Monday

    private static Position Applied(FixedIncomeIndex index, decimal? percent, decimal? rate, DateOnly? maturity = null)
    {
        var position = Position.CreateApplication(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Day, index, percent, rate, maturity, Time);
        Assert.True(position.Apply(new MovementInput(PositionMovementKind.Opening, Day, InvestedAmount: 1000m), true, Time).IsSuccess);
        return position;
    }

    private static PositionValuation Valued(Position p, DateOnly on, decimal value, ValuationSource source) =>
        PositionValuation.Create(p.UserId, p.Id, on, value, source, Time);

    // 0.05 % a day on each business day from the anchor on.
    private static readonly IndexRate[] Rates = [.. Enumerable.Range(0, 5).Select(i => new IndexRate(Day.AddDays(i), 0.05m))];

    [Fact]
    public void A_cdi_percentage_compounds_each_business_day_from_the_reported_value()
    {
        var position = Applied(FixedIncomeIndex.Cdi, 110m, null);
        var value = position.CurveValueAt(Day.AddDays(3), [Valued(position, Day, 1000m, ValuationSource.Manual)], [], Rates);

        Assert.Equal(1001.65m, value); // 1000 × (1 + 0.0005 × 1.1)³
    }

    [Fact]
    public void A_fixed_rate_takes_one_252nd_of_the_year_per_business_day()
    {
        var position = Applied(FixedIncomeIndex.Pre, null, 12m);
        var value = position.CurveValueAt(Day.AddDays(3), [Valued(position, Day, 1000m, ValuationSource.Manual)], [], Rates);

        Assert.Equal(1001.35m, value); // 1000 × 1.12^(3/252)
    }

    [Fact]
    public void Generated_values_never_anchor_the_curve()
    {
        var position = Applied(FixedIncomeIndex.Selic, null, null);
        var values = new[]
        {
            Valued(position, Day, 1000m, ValuationSource.Manual),
            Valued(position, Day.AddDays(1), 5000m, ValuationSource.Curve),
            Valued(position, Day.AddDays(2), 5000m, ValuationSource.Quote)
        };

        Assert.Equal(1001.50m, position.CurveValueAt(Day.AddDays(3), values, [], Rates)); // 100 % of the rate, 3 days
    }

    [Fact]
    public void A_redemption_comes_out_before_that_days_rate()
    {
        var position = Applied(FixedIncomeIndex.Cdi, 100m, null);
        var redemption = position.Apply(new MovementInput(PositionMovementKind.Redemption, Day.AddDays(2), GrossAmount: 100m, CurrentValue: 1001.10m), false, Time).Value!;

        var value = position.CurveValueAt(Day.AddDays(3), [Valued(position, Day, 1000m, ValuationSource.Manual)], [redemption], Rates);

        Assert.Equal(901.45m, value); // (1000 × 1.0005² − 100) × 1.0005
    }

    [Fact]
    public void Accrual_stops_at_maturity_and_needs_a_reported_value()
    {
        var position = Applied(FixedIncomeIndex.Cdi, 100m, null, maturity: Day.AddDays(1));

        Assert.Equal(1000.50m, position.CurveValueAt(Day.AddDays(4), [Valued(position, Day, 1000m, ValuationSource.Manual)], [], Rates));
        Assert.Null(position.CurveValueAt(Day.AddDays(4), [], [], Rates));
        Assert.Null(Applied(FixedIncomeIndex.Ipca, null, 6m).CurveValueAt(Day.AddDays(4), [Valued(position, Day, 1000m, ValuationSource.Manual)], [], Rates));
    }

    [Theory]
    [InlineData("stock", "petr4", "Petrobras", "BRL", "brapi", "PETR4")]
    [InlineData("fii", "HGLG11", "CSHG", "BRL", "brapi", "HGLG11")]
    [InlineData("stock", null, "Petrobras", "BRL", null, null)]
    [InlineData("crypto", "BTC", "Bitcoin", "BRL", "coingecko", "bitcoin")]
    [InlineData("crypto", null, "Render Token", "BRL", "coingecko", "render-token")]
    [InlineData("currency", "USD", "Dólar", "BRL", "ptax", "USD")]
    [InlineData("currency", "USD", "Dólar", "USD", null, null)]
    [InlineData("cdb", "X", "CDB", "BRL", null, null)]
    [InlineData(null, "PETR4", "Own class", "BRL", null, null)]
    public void Each_class_has_its_default_quote(string? classCode, string? code, string name, string currency, string? source, string? symbol)
    {
        var (s, sym) = Asset.DefaultQuote(classCode, code, name, CurrencyCode.Create(currency));

        Assert.Equal(source, s?.Value);
        Assert.Equal(symbol, sym);
    }

    [Fact]
    public void A_manual_refresh_waits_fifteen_minutes()
    {
        var clock = new FixedTimeProvider(Time.GetUtcNow());
        var throttle = new QuoteRefreshThrottle(clock);
        var user = Guid.NewGuid();

        Assert.True(throttle.TryEnter(user));
        Assert.False(throttle.TryEnter(user));
        Assert.True(throttle.TryEnter(Guid.NewGuid()));
        clock.Advance(TimeSpan.FromMinutes(15));
        Assert.True(throttle.TryEnter(user));
    }

    [Fact]
    public async Task Sources_read_the_answers_of_each_api()
    {
        var brapi = new BrapiPriceSource(Http("""{"results":[{"symbol":"PETR4","regularMarketPrice":38.89,"regularMarketTime":"2026-12-16T16:33:30.000Z"}]}"""),
            Options.Create(new MarketPricesOptions()));
        Assert.Equal([new(new DateOnly(2026, 12, 16), 38.89m)], await brapi.FetchAsync("PETR4", "BRL", Day, Day));

        var coin = new CoinGeckoPriceSource(Http("""{"bitcoin":{"usd":42651,"brl":246137}}"""), Options.Create(new MarketPricesOptions()), Time);
        Assert.Equal([new(Day, 246137m)], await coin.FetchAsync("bitcoin", "BRL", Day, Day));

        var ptax = new PtaxPriceSource(Http("""
            {"value":[
              {"cotacaoCompra":5.40,"cotacaoVenda":5.41,"dataHoraCotacao":"2026-12-10 13:04:21.1","tipoBoletim":"Fechamento"},
              {"cotacaoCompra":5.50,"cotacaoVenda":5.51,"dataHoraCotacao":"2026-12-11 10:05:13.58","tipoBoletim":"Abertura"}]}
            """));
        Assert.Equal([new(new DateOnly(2026, 12, 10), 5.41m)], await ptax.FetchAsync("USD", null, Day, Day));

        var sgs = new SgsIndexSource(Http("""[{"data":"01/12/2026","valor":"0.050788"},{"data":"02/12/2026","valor":"0.050788"}]"""));
        var rates = await sgs.FetchAsync(MarketQuotes.CdiSymbol, null, Day, Day);
        Assert.Equal([new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2)], rates.Select(r => r.On));
        Assert.All(rates, r => Assert.Equal(0.050788m, r.Value));
    }

    private static HttpClient Http(string json) => new(new Canned(json));

    private sealed class Canned(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
    }
}
