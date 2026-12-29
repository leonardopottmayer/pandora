using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.SetTransactionCollections;

public sealed record SetTransactionCollectionsInput(Guid UserId, Guid TransactionId, IReadOnlyList<Guid> CollectionIds);

/// <summary>Replaces the whole set of collections one transaction is in, and returns their ids.</summary>
[RequiresPermission(FinancesPermissions.Collections.Assign)]
public sealed class SetTransactionCollectionsCommand(SetTransactionCollectionsInput input)
    : CommandBase<SetTransactionCollectionsInput, IReadOnlyList<Guid>>(input);
