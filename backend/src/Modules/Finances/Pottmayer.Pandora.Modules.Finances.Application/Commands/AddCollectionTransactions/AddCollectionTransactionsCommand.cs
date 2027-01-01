using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.AddCollectionTransactions;

public sealed record AddCollectionTransactionsInput(Guid UserId, Guid CollectionId, IReadOnlyList<Guid> TransactionIds);

/// <summary>Puts transactions in a collection, skipping the ones already there. Returns how many were added.</summary>
[RequiresPermission(FinancesPermissions.Collections.Assign)]
public sealed class AddCollectionTransactionsCommand(AddCollectionTransactionsInput input)
    : CommandBase<AddCollectionTransactionsInput, int>(input);
