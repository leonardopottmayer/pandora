using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Finances;

/// <summary>
/// Quotes over HTTP with fake market sources: an asset's default quote, the refresh writing a quoted and a
/// curve value, a reported value winning on its date, a failing source keeping the last value, and the
/// 15-minute limit on the button.
/// </summary>
[Collection("Integration")]
public sealed class MarketQuotesTests : IAsyncLifetime
{
    private const string Base = "/api/v1/finances";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly FakeSource _brapi = new(MarketSource.Brapi);
    private readonly FakeSource _sgs = new(MarketSource.Sgs);
    private readonly WebApplicationFactory<Program> _host;
    private HttpClient _client = null!;

    public MarketQuotesTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IMarketPriceSource>();
            s.AddSingleton<IMarketPriceSource>(_brapi);
            s.AddSingleton<IMarketPriceSource>(_sgs);
        }));
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        _client = _host.CreateClient();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_ticker_is_quoted_by_default_and_the_refresh_values_it_once_per_window()
    {
        await AuthAsync("quotes1");
        var account = await PostAsync("/accounts", new { name = "XP", type = "investment", currency = "BRL", displayOrder = 0, openingBalance = 10000 });
        var asset = await CreateAssetAsync("stock", "Petrobras", "petr4");
        Assert.Equal(("brapi", "PETR4"), (asset["quoteSource"]!.GetValue<string>(), asset["quoteSymbol"]!.GetValue<string>()));

        var position = await PostAsync("/positions", new
        {
            accountId = Id(account), assetId = Id(asset), kind = "buy", occurredOn = "2026-12-01", quantity = 100, unitPrice = 30
        });
        _brapi.Quotes = [new(new DateOnly(2026, 12, 15), 38.89m)];

        var refreshed = await _client.PostAsync($"{Base}/investments/refresh-quotes", null);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        Assert.Equal(1, (await refreshed.Content.ReadFromJsonAsync<JsonObject>())!["data"]!.GetValue<int>());

        var detail = (await GetAsync($"/positions/{Id(position)}"))["position"]!;
        Assert.Equal(3889m, detail["currentValue"]!.Dec());
        Assert.Equal("2026-12-15", detail["valuedOn"]!.GetValue<string>());
        Assert.Equal("quote", detail["valuationSource"]!.GetValue<string>());

        var again = await _client.PostAsync($"{Base}/investments/refresh-quotes", null);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task A_reported_value_wins_and_a_failing_source_keeps_the_last_value()
    {
        await AuthAsync("quotes2");
        var account = await PostAsync("/accounts", new { name = "XP", type = "investment", currency = "BRL", displayOrder = 0, openingBalance = 10000 });
        var asset = await CreateAssetAsync("stock", "Vale", "VALE3");
        var position = await PostAsync("/positions", new
        {
            accountId = Id(account), assetId = Id(asset), kind = "buy", occurredOn = "2026-12-01", quantity = 10, unitPrice = 60
        });
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync($"{Base}/positions/valuations",
            new { valuedOn = "2026-12-15", items = new[] { new { positionId = Id(position), value = 700 } } })).StatusCode);

        _brapi.Fail = true;
        Assert.Equal(0, await RefreshAsync());
        _brapi.Fail = false;
        _brapi.Quotes = [new(new DateOnly(2026, 12, 15), 65m)];
        // Through the job (no window): the price is stored, but the reported 700 stays on its date.
        using var scope = _host.Services.CreateScope();
        var job = scope.ServiceProvider.GetRequiredService<MarketQuotes>();
        Assert.Equal(0, await job.RefreshAsync(null, CancellationToken.None));

        var detail = (await GetAsync($"/positions/{Id(position)}"))["position"]!;
        Assert.Equal(700m, detail["currentValue"]!.Dec());
        Assert.Equal("manual", detail["valuationSource"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_cdi_application_follows_the_curve_from_its_reported_value()
    {
        await AuthAsync("quotes3");
        var account = await PostAsync("/accounts", new { name = "Inter", type = "investment", currency = "BRL", displayOrder = 0, openingBalance = 5000 });
        var asset = await CreateAssetAsync("cdb", "CDB Inter", null);
        Assert.Null(asset["quoteSource"]);
        var position = await PostAsync("/positions", new
        {
            accountId = Id(account), assetId = Id(asset), kind = "opening", occurredOn = "2026-12-01",
            investedAmount = 1000, currentValue = 1000, index = "cdi", indexPercent = 100, maturityOn = "2099-01-02"
        });
        _sgs.Quotes = [new(new DateOnly(2026, 12, 1), 0.05m), new(new DateOnly(2026, 12, 2), 0.05m), new(new DateOnly(2026, 12, 3), 0.05m)];

        Assert.Equal(1, await RefreshAsync());

        var detail = (await GetAsync($"/positions/{Id(position)}"))["position"]!;
        Assert.Equal(1001.00m, detail["currentValue"]!.Dec()); // two days of 0.05 % up to the last rate's date
        Assert.Equal("2026-12-03", detail["valuedOn"]!.GetValue<string>());
        Assert.Equal("curve", detail["valuationSource"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_quote_can_be_turned_off_or_refused()
    {
        await AuthAsync("quotes4");
        var classes = (await _client.GetFromJsonAsync<JsonObject>($"{Base}/asset-classes"))!["data"]!.AsArray();
        var stock = classes.First(c => c!["code"]?.GetValue<string>() == "stock")!["id"]!.GetValue<Guid>();

        var off = await PostAsync("/assets", new { assetClassId = stock, name = "Unlisted", code = "XPTO3", currency = "BRL", quoteSource = "none" });
        Assert.Null(off["quoteSource"]);

        var sgs = await _client.PostAsJsonAsync($"{Base}/assets", new { assetClassId = stock, name = "Bad", currency = "BRL", quoteSource = "sgs", quoteSymbol = "cdi" });
        Assert.Equal(HttpStatusCode.BadRequest, sgs.StatusCode);

        var on = await _client.PutAsJsonAsync($"{Base}/assets/{Id(off)}", new { name = "Unlisted", code = "XPTO3", quoteSource = "brapi", quoteSymbol = "xpto3" });
        var data = (await on.Content.ReadFromJsonAsync<JsonObject>())!["data"]!;
        Assert.Equal("XPTO3", data["quoteSymbol"]!.GetValue<string>());
    }

    private async Task<int> RefreshAsync()
    {
        var response = await _client.PostAsync($"{Base}/investments/refresh-quotes", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonObject>())!["data"]!.GetValue<int>();
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<JsonObject> CreateAssetAsync(string classCode, string name, string? code)
    {
        var classes = (await _client.GetFromJsonAsync<JsonObject>($"{Base}/asset-classes"))!["data"]!.AsArray();
        var classId = classes.First(c => c!["code"]?.GetValue<string>() == classCode)!["id"]!.GetValue<Guid>();
        return await PostAsync("/assets", new { assetClassId = classId, name, code, currency = "BRL" });
    }

    private async Task<JsonObject> PostAsync(string path, object body)
    {
        var response = await _client.PostAsJsonAsync(Base + path, body);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {(int)response.StatusCode} {json}");
        return json!["data"]!.AsObject();
    }

    private async Task<JsonObject> GetAsync(string path)
        => (await _client.GetFromJsonAsync<JsonObject>(Base + path))!["data"]!.AsObject();

    private static Guid Id(JsonNode node) => node["id"]!.GetValue<Guid>();

    private sealed class FakeSource(MarketSource source) : IMarketPriceSource
    {
        public IReadOnlyList<MarketQuote> Quotes { get; set; } = [];
        public bool Fail { get; set; }

        public MarketSource Source => source;

        public Task<IReadOnlyList<MarketQuote>> FetchAsync(string symbol, string? currency, DateOnly from, DateOnly to, CancellationToken ct = default) =>
            Fail ? throw new HttpRequestException("down") : Task.FromResult(Quotes);
    }
}
