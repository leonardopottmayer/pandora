using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTransactionCollections;

public sealed record GetTransactionCollectionsInput(Guid UserId, Guid TransactionId);

/// <summary>The ids of the collections one transaction is in.</summary>
[RequiresPermission(FinancesPermissions.Collections.Read)]
public sealed class GetTransactionCollectionsQuery(GetTransactionCollectionsInput input)
    : QueryBase<GetTransactionCollectionsInput, IReadOnlyList<Guid>>(input);
