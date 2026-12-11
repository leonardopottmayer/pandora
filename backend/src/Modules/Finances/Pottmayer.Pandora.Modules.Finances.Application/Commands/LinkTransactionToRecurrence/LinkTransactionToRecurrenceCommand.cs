using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.LinkTransactionToRecurrence;

public sealed record LinkTransactionToRecurrenceInput(Guid UserId, Guid TransactionId, Guid RecurringTransactionId);

/// <summary>
/// What linking did besides marking the transaction: the open suggestion of that period it resolved,
/// or the scheduled date it took the place of (so the template does not generate it again).
/// </summary>
public sealed record LinkTransactionToRecurrenceResult(
    TransactionDto Transaction,
    Guid? ResolvedPendingId,
    DateOnly? SkippedOccurrenceOn);

/// <summary>
/// Marks a transaction the user already has (entered by hand or imported) as a recurring template's
/// occurrence for its period. See <see cref="LinkTransactionToRecurrenceCommandHandler"/>.
/// </summary>
[RequiresPermission(FinancesPermissions.Recurrences.Update)]
public sealed class LinkTransactionToRecurrenceCommand(LinkTransactionToRecurrenceInput input)
    : CommandBase<LinkTransactionToRecurrenceInput, LinkTransactionToRecurrenceResult>(input);
