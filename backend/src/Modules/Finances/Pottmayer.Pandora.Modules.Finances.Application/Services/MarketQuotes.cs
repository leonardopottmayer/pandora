using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Services;

/// <summary>
/// Keeps investment values current from market data (quotes, part 2): fetches the prices and index rates the
/// open positions need into <c>fin026</c>, then writes each position's generated value (<c>fin024</c>): quantity ×
/// latest price for a quoted asset, the index curve for CDI, Selic and fixed-rate applications. A value the user
/// reported on the same date is never overwritten. A source that fails is logged and the position keeps its last
/// value. Everything is idempotent: running twice on a day writes the same rows.
/// </summary>
public sealed class MarketQuotes(
    IUnitOfWorkFactory factory,
    IEnumerable<IMarketPriceSource> sources,
    TimeProvider timeProvider,
    ILogger<MarketQuotes> logger)
{
    /// <summary>The CDI (12) and Selic (11) daily series codes at the Central Bank's SGS.</summary>
    public const string CdiSymbol = "cdi";
    public const string SelicSymbol = "selic";

    // The SGS answers at most 10 years per query; older anchors start from there.
    private const int MaxSeriesYears = 10;

    private static readonly TimeZoneInfo MarketZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    /// <summary>The B3's day, which market dates follow whatever the user's zone.</summary>
    public DateOnly MarketToday => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), MarketZone).DateTime);

    /// <summary>Refreshes one user's positions, or everyone's (the daily job). Returns how many values were written.</summary>
    public async Task<int> RefreshAsync(Guid? userId, CancellationToken ct)
    {
        var today = MarketToday;
        var books = await LoadAsync(userId, ct);
        if (books.Count == 0) return 0;

        await FetchPricesAsync(books, today, ct);
        var cdi = await FetchSeriesAsync(books, FixedIncomeIndex.Cdi, today, ct);
        var selic = await FetchSeriesAsync(books, FixedIncomeIndex.Selic, today, ct);

        var written = 0;
        foreach (var book in books)
            written += await WriteValuesAsync(book, cdi, selic, ct);
        return written;
    }

    /// <summary>One user's open positions with their assets, values and movements.</summary>
    private sealed record Book(
        Guid UserId, IReadOnlyList<Position> Positions, IReadOnlyDictionary<Guid, Asset> Assets,
        ILookup<Guid, PositionValuation> Valuations, ILookup<Guid, PositionMovement> Movements);

    private async Task<IReadOnlyList<Book>> LoadAsync(Guid? userId, CancellationToken ct)
    {
        var result = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var positions = ctx.AcquireRepository<IPositionRepository>();
            var users = userId is { } one ? [one] : await positions.ListUserIdsWithOpenAsync(token);
            var books = new List<Book>();
            foreach (var user in users)
            {
                var open = await positions.ListAsync(user, null, openOnly: true, token);
                if (open.Count == 0) continue;
                var ids = open.Select(p => p.Id).ToList();
                var assets = await ctx.AcquireRepository<IAssetRepository>().GetByIdsAsync(open.Select(p => p.AssetId).Distinct().ToList(), user, token);
                var valuations = await ctx.AcquireRepository<IPositionValuationRepository>().ListByPositionsAsync(ids, token);
                var movements = await ctx.AcquireRepository<IPositionMovementRepository>().ListByPositionsAsync(ids, token);
                books.Add(new Book(user, open, assets.ToDictionary(a => a.Id),
                    valuations.ToLookup(v => v.PositionId), movements.ToLookup(m => m.PositionId)));
            }

            return Result<IReadOnlyList<Book>>.Success(books);
        }, cancellationToken: ct);

        return result.Value ?? [];
    }

    private static bool IsQuoted(Position p, Asset? asset) => p.IsUnit && asset?.QuoteSource is not null;

    private async Task FetchPricesAsync(IReadOnlyList<Book> books, DateOnly today, CancellationToken ct)
    {
        var symbols = books
            .SelectMany(b => b.Positions.Select(p => b.Assets.GetValueOrDefault(p.AssetId)).Where(a => a is not null))
            .Where(a => a!.QuoteSource is not null)
            .Select(a => (Source: a!.QuoteSource!, Symbol: a.QuoteSymbol!, Currency: a.Currency.Value))
            .Distinct();

        foreach (var (source, symbol, currency) in symbols)
        {
            var quotes = await TryFetchAsync(source, symbol, currency, today.AddDays(-7), today, ct);
            if (quotes.Count > 0) await SaveAsync(source, symbol, currency, [quotes.MaxBy(q => q.On)!], ct);
        }
    }

    /// <summary>
    /// The CDI or Selic rates the applications on that index need, from the oldest reported value on (the CDI also
    /// gives a fixed rate its business days). Only the days not stored yet are fetched.
    /// </summary>
    private async Task<IReadOnlyList<IndexRate>> FetchSeriesAsync(IReadOnlyList<Book> books, FixedIncomeIndex index, DateOnly today, CancellationToken ct)
    {
        var anchors = books.SelectMany(b => b.Positions
                .Where(p => !p.IsUnit && (p.Index == index || (index == FixedIncomeIndex.Cdi && p.Index == FixedIncomeIndex.Pre)))
                .SelectMany(p => b.Valuations[p.Id].Where(v => !v.Source.IsGenerated).Select(v => v.ValuedOn)))
            .ToList();
        if (anchors.Count == 0) return [];

        var symbol = index == FixedIncomeIndex.Selic ? SelicSymbol : CdiSymbol;
        var from = anchors.Min();
        var floor = today.AddYears(-MaxSeriesYears).AddDays(1);
        if (from < floor) from = floor;

        var stored = await LoadSeriesAsync(symbol, from, ct);
        var fetchFrom = stored.Count > 0 && stored[0].On <= from ? stored[^1].On.AddDays(1) : from;
        if (fetchFrom <= today)
        {
            var quotes = await TryFetchAsync(MarketSource.Sgs, symbol, null, fetchFrom, today, ct);
            if (quotes.Count > 0)
            {
                await SaveAsync(MarketSource.Sgs, symbol, null, quotes, ct);
                stored = await LoadSeriesAsync(symbol, from, ct);
            }
        }

        return stored;
    }

    private async Task<IReadOnlyList<IndexRate>> LoadSeriesAsync(string symbol, DateOnly from, CancellationToken ct)
    {
        var result = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var rows = await ctx.AcquireRepository<IMarketPriceRepository>().ListSeriesAsync(MarketSource.Sgs, symbol, from, token);
            return Result<IReadOnlyList<IndexRate>>.Success([.. rows.Select(r => new IndexRate(r.PriceOn, r.Value))]);
        }, cancellationToken: ct);
        return result.Value ?? [];
    }

    private async Task<IReadOnlyList<MarketQuote>> TryFetchAsync(
        MarketSource source, string symbol, string? currency, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var api = sources.FirstOrDefault(s => s.Source == source);
        if (api is null) return [];
        try
        {
            return await api.FetchAsync(symbol, currency, from, to, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Market source {Source} failed for {Symbol}; positions keep their last value.", source.Value, symbol);
            return [];
        }
    }

    private async Task SaveAsync(MarketSource source, string symbol, string? currency, IReadOnlyList<MarketQuote> quotes, CancellationToken ct) =>
        await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var prices = ctx.AcquireRepository<IMarketPriceRepository>();
            foreach (var quote in quotes)
            {
                if (await prices.FindAsync(source, symbol, currency, quote.On, token) is { } row)
                {
                    row.Refresh(quote.Value, timeProvider);
                    await prices.UpdateAsync(row, token);
                }
                else
                    await prices.AddAsync(MarketPrice.Create(source, symbol, currency, quote.On, quote.Value, timeProvider), token);
            }

            return Result<bool>.Success(true);
        }, cancellationToken: ct);

    private async Task<int> WriteValuesAsync(Book book, IReadOnlyList<IndexRate> cdi, IReadOnlyList<IndexRate> selic, CancellationToken ct)
    {
        var result = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var prices = ctx.AcquireRepository<IMarketPriceRepository>();
            var values = ctx.AcquireRepository<IPositionValuationRepository>();
            var written = 0;

            foreach (var position in book.Positions)
            {
                var asset = book.Assets.GetValueOrDefault(position.AssetId);
                (DateOnly On, decimal Value, ValuationSource Source)? computed = null;

                if (IsQuoted(position, asset))
                {
                    var price = await prices.GetLatestAsync(asset!.QuoteSource!, asset.QuoteSymbol!, asset.Currency.Value, token);
                    if (price is not null && position.Quantity is > 0m)
                        computed = (price.PriceOn, position.Quantity.Value * price.Value, ValuationSource.Quote);
                }
                else if (!position.IsUnit)
                {
                    var rates = position.Index == FixedIncomeIndex.Selic ? selic : cdi;
                    if (rates.Count > 0)
                    {
                        var until = rates[^1].On;
                        if (position.MaturityOn is { } maturity && maturity < until) until = maturity;
                        var reported = book.Valuations[position.Id].Where(v => !v.Source.IsGenerated).Select(v => v.ValuedOn).DefaultIfEmpty().Max();
                        if (until > reported && position.CurveValueAt(until, book.Valuations[position.Id], book.Movements[position.Id], rates) is { } curve)
                            computed = (until, curve, ValuationSource.Curve);
                    }
                }

                if (computed is not { } c) continue;

                // A value the user reported (or imported) on that date wins over the generated one.
                var existing = await values.FindOnDateAsync(position.Id, c.On, token);
                if (existing is not null && !existing.Source.IsGenerated) continue;
                if (existing is null)
                    await values.AddAsync(PositionValuation.Create(book.UserId, position.Id, c.On, c.Value, c.Source, timeProvider), token);
                else if (existing.Value != Position.RoundMoney(c.Value) || existing.Source != c.Source)
                {
                    existing.Replace(c.Value, c.Source);
                    await values.UpdateAsync(existing, token);
                }
                else continue;

                written++;
            }

            return Result<int>.Success(written);
        }, cancellationToken: ct);

        return result.Value;
    }
}
