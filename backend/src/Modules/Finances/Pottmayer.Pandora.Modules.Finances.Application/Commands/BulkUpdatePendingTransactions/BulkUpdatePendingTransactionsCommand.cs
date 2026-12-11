using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.BulkUpdatePendingTransactions;

/// <summary>
/// Fields to apply to every selected suggestion; a null field is left as it is. Giving either
/// category replaces the suggestion's category with that one (system and user are exclusive).
/// </summary>
public sealed record BulkUpdatePendingTransactionsInput(
    Guid UserId,
    IReadOnlyList<Guid> Ids,
    string? Description = null,
    string? Payee = null,
    string? Notes = null,
    Guid? SystemCategoryId = null,
    Guid? UserCategoryId = null);

/// <summary>
/// Edits several inbox suggestions at once (e.g. the same category for all of them). All or nothing:
/// if any id is missing or already decided, none is changed.
/// </summary>
[RequiresPermission(FinancesPermissions.Pending.Update)]
public sealed class BulkUpdatePendingTransactionsCommand(BulkUpdatePendingTransactionsInput input)
    : CommandBase<BulkUpdatePendingTransactionsInput, IReadOnlyList<PendingTransactionDto>>(input);
