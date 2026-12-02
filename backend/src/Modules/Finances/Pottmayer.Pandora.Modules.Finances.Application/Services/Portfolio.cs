using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Finances.Application.Services;

/// <summary>
/// Every position, open or closed, held in the user's accounts of one currency, with all its movements and
/// reported values: what the investment charts look back over.
/// </summary>
internal sealed record Portfolio(
    IReadOnlySet<Guid> AccountIds,
    IReadOnlyList<Position> Positions,
    ILookup<Guid, PositionMovement> Movements,
    ILookup<Guid, PositionValuation> Valuations)
{
    // ponytail: loads the whole history in memory; per-month sums in SQL if portfolios grow to many thousands of movements.
    public static async Task<Portfolio> LoadAsync(IDataContext ctx, Guid userId, string currency, CancellationToken ct)
    {
        var code = CurrencyCode.Create(currency);
        var accountIds = (await ctx.AcquireRepository<IAccountRepository>().GetAllForUserAsync(userId, includeArchived: true, ct))
            .Where(a => a.Currency == code).Select(a => a.Id).ToHashSet();
        var positions = (await ctx.AcquireRepository<IPositionRepository>().ListAsync(userId, null, openOnly: false, ct))
            .Where(p => accountIds.Contains(p.AccountId)).ToList();
        var ids = positions.Select(p => p.Id).ToList();
        var movements = await ctx.AcquireRepository<IPositionMovementRepository>().ListByPositionsAsync(ids, ct);
        var valuations = await ctx.AcquireRepository<IPositionValuationRepository>().ListByPositionsAsync(ids, ct);
        return new Portfolio(accountIds, positions, movements.ToLookup(m => m.PositionId), valuations.ToLookup(v => v.PositionId));
    }

    /// <summary>What the portfolio was worth at the end of <paramref name="day"/>.</summary>
    public decimal ValueAt(DateOnly day) => Positions.Sum(p => p.ValueAt(day, Valuations[p.Id], Movements[p.Id]));
}
