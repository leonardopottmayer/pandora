using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.MoveTransactionToStatement;

public sealed record MoveTransactionToStatementInput(Guid UserId, Guid TransactionId, Guid StatementId);

/// <summary>
/// Moves a card purchase or refund to another statement of the same card, whatever that statement's
/// status, and recomputes both statements' totals.
/// </summary>
[RequiresPermission(FinancesPermissions.Transactions.Update)]
public sealed class MoveTransactionToStatementCommand(MoveTransactionToStatementInput input)
    : CommandBase<MoveTransactionToStatementInput, TransactionDto>(input);
