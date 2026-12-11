using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Auditing;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.LinkTransactionToRecurrence;

/// <summary>
/// Links the transaction to the template, then settles the template's occurrence for the same period
/// so it is not counted twice: an open inbox suggestion of that period is resolved as this
/// transaction; with none, a scheduled date still to come is skipped. "Same period" means within half
/// the template's interval of the transaction's date (about two weeks for a monthly bill).
/// </summary>
public sealed class LinkTransactionToRecurrenceCommandHandler(
    IUnitOfWorkFactory factory,
    TimeProvider timeProvider)
    : CommandHandlerBase<LinkTransactionToRecurrenceCommand, LinkTransactionToRecurrenceResult>
{
    protected override async Task<Result<LinkTransactionToRecurrenceResult>> HandleAsync(
        LinkTransactionToRecurrenceCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var now = timeProvider.GetUtcNow();

        var result = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var txRepo = ctx.AcquireRepository<ITransactionRepository>();
            var recurringRepo = ctx.AcquireRepository<IRecurringTransactionRepository>();
            var pendingRepo = ctx.AcquireRepository<IPendingTransactionRepository>();

            var tx = await txRepo.FindByIdForUserAsync(input.TransactionId, input.UserId, token);
            if (tx is null) return Result<LinkTransactionToRecurrenceResult>.Failure([TransactionErrors.NotFound]);
            var recurring = await recurringRepo.FindByIdForUserAsync(input.RecurringTransactionId, input.UserId, token);
            if (recurring is null) return Result<LinkTransactionToRecurrenceResult>.Failure([RecurringTransactionErrors.NotFound]);

            if (!tx.LinkToRecurrence(recurring.Id))
                return Result<LinkTransactionToRecurrenceResult>.Failure([TransactionErrors.LinkedToAnotherRecurrence]);
            await txRepo.UpdateAsync(tx, token);

            var next = recurring.NextOccurrenceOn;
            var halfPeriod = (recurring.GetRule().NextOccurrenceAfter(next).DayNumber - next.DayNumber) / 2;
            int DistanceTo(DateOnly date) => Math.Abs(date.DayNumber - tx.OccurredOn.DayNumber);

            Guid? resolvedPendingId = null;
            DateOnly? skippedOn = null;

            var samePeriodPending = (await pendingRepo.GetOpenForRecurrenceAsync(recurring.Id, input.UserId, token))
                .Where(p => DistanceTo(p.OccurredOn) <= halfPeriod)
                .MinBy(p => DistanceTo(p.OccurredOn));

            if (samePeriodPending is not null)
            {
                samePeriodPending.MarkLinkedToExisting(tx.Id, input.UserId, timeProvider);
                await pendingRepo.UpdateAsync(samePeriodPending, token);
                await PendingAttachments.MoveToTransactionAsync(
                    ctx.AcquireRepository<IAttachmentRepository>(), input.UserId, samePeriodPending.Id, tx.Id, token);
                await ctx.RecordAsync(input.UserId, input.UserId, PendingTransactionEvents.EntityType, samePeriodPending.Id,
                    PendingTransactionEvents.Linked, now, new { transactionId = tx.Id }, ct: token);
                resolvedPendingId = samePeriodPending.Id;
            }
            else if (!recurring.IsFinished && DistanceTo(next) <= halfPeriod)
            {
                recurring.AdvanceCursor(next);
                await recurringRepo.UpdateAsync(recurring, token);
                skippedOn = next;
                if (recurring.IsFinished)
                    await ctx.RecordAsync(input.UserId, input.UserId, RecurringTransactionEvents.EntityType, recurring.Id,
                        RecurringTransactionEvents.Finished, now, ct: token);
            }

            await ctx.RecordAsync(input.UserId, input.UserId, TransactionEvents.EntityType, tx.Id,
                TransactionEvents.LinkedToRecurrence, now, new { recurringTransactionId = recurring.Id }, ct: token);
            await ctx.RecordAsync(input.UserId, input.UserId, RecurringTransactionEvents.EntityType, recurring.Id,
                RecurringTransactionEvents.OccurrenceLinked, now,
                new { transactionId = tx.Id, resolvedPendingId, skippedOccurrenceOn = skippedOn }, ct: token);

            return Result<LinkTransactionToRecurrenceResult>.Success(
                new LinkTransactionToRecurrenceResult(TransactionDto.From(tx), resolvedPendingId, skippedOn));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
