using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPacks;

public sealed record GetPacksInput(Guid UserId);

/// <summary>The packs the user may add items from: free system packs, those granted to them, and their own.</summary>
[RequiresPermission(WhiteboardsPermissions.Packs.Read)]
public sealed class GetPacksQuery(GetPacksInput input) : QueryBase<GetPacksInput, IReadOnlyList<PackDto>>(input);
