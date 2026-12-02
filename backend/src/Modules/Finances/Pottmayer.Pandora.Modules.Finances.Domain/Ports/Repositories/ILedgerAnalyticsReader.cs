using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;

/// <summary>
/// The ledger summed for the charts. Only posted <c>income</c>, <c>expense</c> and <c>refund</c> count:
/// transfers, investment movements, adjustments and statement payments are money moving between the
/// user's own places, and counting the payment would add a card purchase twice.
/// </summary>
public interface ILedgerAnalyticsReader : IRepository
{
    /// <summary>
    /// Posted sums in one currency between <paramref name="from"/> and <paramref name="to"/> (inclusive), one row
    /// per day, kind and category. With places, only entries on those accounts or cards count.
    /// </summary>
    Task<IReadOnlyList<LedgerSum>> SumAsync(
        Guid userId, string currency, DateOnly from, DateOnly to, LedgerPlaces places, CancellationToken ct = default);
}

/// <summary>Entries of one kind and category on one day, summed (always positive, like the ledger's amounts).</summary>
public sealed record LedgerSum(DateOnly OccurredOn, string Kind, Guid? SystemCategoryId, Guid? UserCategoryId, decimal Amount);

/// <summary>The accounts and cards to sum; both empty means everywhere.</summary>
public sealed record LedgerPlaces(IReadOnlyCollection<Guid> AccountIds, IReadOnlyCollection<Guid> CardIds)
{
    public static readonly LedgerPlaces Everywhere = new([], []);

    public bool IsEverywhere => AccountIds.Count == 0 && CardIds.Count == 0;
}
