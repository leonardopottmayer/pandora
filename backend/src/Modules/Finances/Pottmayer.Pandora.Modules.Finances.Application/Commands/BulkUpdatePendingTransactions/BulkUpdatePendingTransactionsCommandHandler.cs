using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Auditing;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.BulkUpdatePendingTransactions;

public sealed class BulkUpdatePendingTransactionsCommandHandler(
    IUnitOfWorkFactory factory,
    TimeProvider timeProvider)
    : CommandHandlerBase<BulkUpdatePendingTransactionsCommand, IReadOnlyList<PendingTransactionDto>>
{
    protected override async Task<Result<IReadOnlyList<PendingTransactionDto>>> HandleAsync(
        BulkUpdatePendingTransactionsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var ids = input.Ids.Distinct().ToList();
        var description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        var payee = string.IsNullOrWhiteSpace(input.Payee) ? null : input.Payee.Trim();
        var notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        var changesCategory = input.SystemCategoryId is not null || input.UserCategoryId is not null;

        if (ids.Count == 0 || (description, payee, notes, changesCategory) is (null, null, null, false))
            return Fail(PendingTransactionErrors.EmptyBulkEdit);

        var now = timeProvider.GetUtcNow();

        var result = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var repo = ctx.AcquireRepository<IPendingTransactionRepository>();
            // Only open suggestions come back, so a short list means one is gone or already decided.
            var pendings = await repo.GetPendingByIdsForUserAsync(input.UserId, ids, token);
            if (pendings.Count != ids.Count)
                return Result<IReadOnlyList<PendingTransaction>>.Failure([PendingTransactionErrors.AlreadyDecided]);

            foreach (var pending in pendings)
            {
                var before = new { pending.Description, pending.Payee, pending.Notes, pending.SystemCategoryId, pending.UserCategoryId };

                pending.UpdatePayload(
                    pending.Kind,
                    pending.Amount,
                    pending.OccurredOn,
                    description ?? pending.Description,
                    payee ?? pending.Payee,
                    notes ?? pending.Notes,
                    changesCategory ? input.SystemCategoryId : pending.SystemCategoryId,
                    changesCategory ? input.UserCategoryId : pending.UserCategoryId,
                    pending.SuggestedStatementId);

                await repo.UpdateAsync(pending, token);
                await ctx.RecordAsync(input.UserId, input.UserId, PendingTransactionEvents.EntityType, pending.Id,
                    PendingTransactionEvents.Edited, now, new
                    {
                        bulk = true,
                        before,
                        after = new { pending.Description, pending.Payee, pending.Notes, pending.SystemCategoryId, pending.UserCategoryId }
                    }, ct: token);
            }

            return Result<IReadOnlyList<PendingTransaction>>.Success(pendings);
        }, cancellationToken: ct);

        return result.IsFailure
            ? Fail([.. result.Errors])
            : Ok(result.Value!.Select(PendingTransactionDto.From).ToList());
    }
}
