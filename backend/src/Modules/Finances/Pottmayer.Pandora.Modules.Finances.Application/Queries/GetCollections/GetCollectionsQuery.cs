using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCollections;

public sealed record GetCollectionsInput(Guid UserId);

/// <summary>The user's collections with their totals, newest first.</summary>
[RequiresPermission(FinancesPermissions.Collections.Read)]
public sealed class GetCollectionsQuery(GetCollectionsInput input)
    : QueryBase<GetCollectionsInput, IReadOnlyList<CollectionDto>>(input);
