using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.Repositories;

public sealed class TransactionRepository(IDataContextAccessor accessor)
    : StandardRepository<Transaction, Guid>(accessor), ITransactionRepository
{
    /// <summary>
    /// Cap applied when a text filter is active: system-described entries (e.g. "Saldo inicial",
    /// "Pagamento da fatura ...") are stored with an empty <c>description</c> and only rendered at
    /// read time, so they can't be matched in SQL. We widen the query to include all of them and let
    /// the application layer re-check the rendered text, hence no DB-side paging in that case.
    /// </summary>
    private const int TextSearchScanLimit = 1000;

    public Task<Transaction?> FindByIdForUserAsync(Guid id, Guid userId, CancellationToken ct = default)
        => Queryable().FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);

    public Task<int> CountByIdsForUserAsync(IReadOnlyCollection<Guid> ids, Guid userId, CancellationToken ct = default)
        => Queryable().CountAsync(t => t.UserId == userId && ids.Contains(t.Id), ct);

    public async Task<IReadOnlyList<Transaction>> GetByTransferGroupAsync(
        Guid transferGroupId, Guid userId, CancellationToken ct = default)
        => await Queryable()
            .Where(t => t.TransferGroupId == transferGroupId && t.UserId == userId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Transaction>> QueryAsync(
        Guid userId, TransactionFilter filter, CancellationToken ct = default)
    {
        var query = Queryable().Where(t => t.UserId == userId);

        if (filter.AccountId is not null)
            query = query.Where(t => t.AccountId == filter.AccountId);
        if (filter.CardStatementId is not null)
            query = query.Where(t => t.CardStatementId == filter.CardStatementId);
        if (filter.CardId is not null)
            query = query.Where(t => t.CardId == filter.CardId);
        if (filter.From is not null)
            query = query.Where(t => t.OccurredOn >= filter.From);
        if (filter.To is not null)
            query = query.Where(t => t.OccurredOn <= filter.To);
        if (filter.Kind is not null)
            query = query.Where(t => t.Kind == TransactionKind.FromValue(filter.Kind));
        if (filter.Status is not null)
            query = query.Where(t => t.Status == TransactionStatus.FromValue(filter.Status));
        if (filter.SystemCategoryId is not null)
            query = query.Where(t => t.SystemCategoryId == filter.SystemCategoryId);
        if (filter.UserCategoryId is not null)
            query = query.Where(t => t.UserCategoryId == filter.UserCategoryId);
        if (filter.Origin is not null)
            query = query.Where(t => t.Origin == EntryOrigin.FromValue(filter.Origin));
        if (filter.Ids is not null)
            query = query.Where(t => filter.Ids.Contains(t.Id));
        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var text = filter.Text.Trim().ToLower();
            // System-described entries (SystemDescription != null) are included regardless of their
            // (empty) raw description — the application layer re-checks the rendered text.
            query = query.Where(t =>
                t.Description.ToLower().Contains(text) ||
                (t.Payee != null && t.Payee.ToLower().Contains(text)) ||
                t.SystemDescription != null);

            return await query
                .OrderByDescending(t => t.OccurredOn)
                .ThenByDescending(t => t.Id)
                .Take(TextSearchScanLimit)
                .ToListAsync(ct);
        }

        return await query
            .OrderByDescending(t => t.OccurredOn)
            .ThenByDescending(t => t.Id)
            .Skip(filter.Skip)
            .Take(filter.Take)
            .ToListAsync(ct);
    }

    public Task<decimal> GetPostedBalanceAsync(Guid accountId, Guid userId, CancellationToken ct = default)
        => SumSignedAsync(accountId, userId, includePending: false, ct);

    public Task<decimal> GetProjectedBalanceAsync(Guid accountId, Guid userId, CancellationToken ct = default)
        => SumSignedAsync(accountId, userId, includePending: true, ct);

    public async Task<IReadOnlyList<Transaction>> GetByStatementAsync(
        Guid statementId, Guid userId, CancellationToken ct = default)
        => await Queryable()
            .Where(t => t.CardStatementId == statementId && t.UserId == userId)
            .OrderBy(t => t.OccurredOn)
            .ThenBy(t => t.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Transaction>> GetByInstallmentPlanAsync(
        Guid installmentPlanId, Guid userId, CancellationToken ct = default)
        => await Queryable()
            .Where(t => t.InstallmentPlanId == installmentPlanId && t.UserId == userId)
            .OrderBy(t => t.InstallmentNumber)
            .ToListAsync(ct);

    public async Task<decimal> GetStatementTotalAsync(
        Guid statementId, Guid userId, CancellationToken ct = default)
    {
        var rows = await Queryable()
            .Where(t => t.CardStatementId == statementId && t.UserId == userId && t.Status == TransactionStatus.Posted)
            .Select(t => new { t.Kind, t.Amount })
            .ToListAsync(ct);

        return rows.Sum(r => r.Amount * r.Kind.StatementSign);
    }

    public async Task<decimal> GetStatementPaidTotalAsync(
        Guid statementId, Guid userId, CancellationToken ct = default)
    {
        var rows = await Queryable()
            .Where(t => t.PaidStatementId == statementId && t.UserId == userId && t.Status == TransactionStatus.Posted)
            .Select(t => t.Amount)
            .ToListAsync(ct);

        return rows.Sum();
    }

    public async Task<decimal> GetUnpaidStatementTotalForCardAsync(
        Guid cardId, Guid userId, CancellationToken ct = default)
    {
        var rows = await Queryable()
            .Where(t => t.CardId == cardId && t.UserId == userId && t.CardStatementId != null && t.Status == TransactionStatus.Posted)
            .Select(t => new { t.CardStatementId, t.Kind, t.Amount })
            .ToListAsync(ct);

        var paid = await Queryable()
            .Where(t => t.PaidStatementId != null && t.UserId == userId)
            .Select(t => new { t.PaidStatementId, t.Amount, t.Status })
            .ToListAsync(ct);

        var totalsByStatement = rows
            .GroupBy(r => r.CardStatementId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount * x.Kind.StatementSign));

        var paidByStatement = paid
            .Where(x => x.Status == TransactionStatus.Posted)
            .GroupBy(x => x.PaidStatementId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        return totalsByStatement.Sum(pair => Math.Max(0m, pair.Value - paidByStatement.GetValueOrDefault(pair.Key)));
    }

    public Task<bool> ExistsReversalForAsync(Guid transactionId, Guid userId, CancellationToken ct = default)
        => Queryable().AnyAsync(t => t.ReversedTransactionId == transactionId && t.UserId == userId, ct);

    public Task<bool> ExistsForCardNumberAsync(Guid cardNumberId, CancellationToken ct = default)
        => Queryable().AnyAsync(t => t.CardNumberId == cardNumberId, ct);

    public async Task<IReadOnlyList<Transaction>> GetDuePendingAsync(DateOnly today, CancellationToken ct = default)
        => await Queryable()
            .Where(t => t.Status == TransactionStatus.Pending && t.AccountId != null && t.OccurredOn <= today)
            .ToListAsync(ct);

    /// <summary>
    /// Signed sum over the account ledger. Kept in memory because the sign is a function of the kind
    /// (a value object); ledger growth is addressed later with balance snapshots (D1), not now.
    /// </summary>
    private async Task<decimal> SumSignedAsync(
        Guid accountId, Guid userId, bool includePending, CancellationToken ct)
    {
        var query = Queryable().Where(t => t.AccountId == accountId && t.UserId == userId);
        query = includePending
            ? query.Where(t => t.Status != TransactionStatus.Void)
            : query.Where(t => t.Status == TransactionStatus.Posted);

        var rows = await query
            .Select(t => new { t.Kind, t.Amount })
            .ToListAsync(ct);

        return rows.Sum(r => r.Amount * r.Kind.Sign);
    }
}
