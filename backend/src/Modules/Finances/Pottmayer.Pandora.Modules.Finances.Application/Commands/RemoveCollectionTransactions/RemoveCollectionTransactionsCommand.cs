using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.RemoveCollectionTransactions;

public sealed record RemoveCollectionTransactionsInput(Guid UserId, Guid CollectionId, IReadOnlyList<Guid> TransactionIds);

/// <summary>Takes transactions out of a collection, ignoring the ones not in it. Returns how many were removed.</summary>
[RequiresPermission(FinancesPermissions.Collections.Assign)]
public sealed class RemoveCollectionTransactionsCommand(RemoveCollectionTransactionsInput input)
    : CommandBase<RemoveCollectionTransactionsInput, int>(input);
