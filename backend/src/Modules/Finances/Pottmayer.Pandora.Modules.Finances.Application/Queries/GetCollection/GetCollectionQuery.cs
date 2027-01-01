using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCollection;

public sealed record GetCollectionInput(Guid UserId, Guid CollectionId);

/// <summary>One collection with its totals.</summary>
[RequiresPermission(FinancesPermissions.Collections.Read)]
public sealed class GetCollectionQuery(GetCollectionInput input)
    : QueryBase<GetCollectionInput, CollectionDto>(input);
