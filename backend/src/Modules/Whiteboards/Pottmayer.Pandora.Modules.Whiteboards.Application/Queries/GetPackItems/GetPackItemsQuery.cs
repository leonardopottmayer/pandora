using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPackItems;

public sealed record GetPackItemsInput(Guid UserId, Guid PackId);

/// <summary>A usable pack's items in their order, with their catalog data.</summary>
[RequiresPermission(WhiteboardsPermissions.Packs.Read)]
public sealed class GetPackItemsQuery(GetPackItemsInput input) : QueryBase<GetPackItemsInput, IReadOnlyList<PackItemDto>>(input);
