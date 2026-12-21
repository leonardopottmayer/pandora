using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.GetItems;

public sealed record GetItemsInput(Guid UserId, Guid? RadarId, Guid? SourceId, string? Tag, bool UnreadOnly, bool SavedOnly, bool ShowHidden, int Skip, int Take, bool ReleasesOnly = false);

/// <summary>The feed, newest first; filtered items only when ShowHidden.</summary>
[RequiresPermission(RadarPermissions.Items.Read)]
public sealed class GetItemsQuery(GetItemsInput input) : QueryBase<GetItemsInput, IReadOnlyList<FeedItemDto>>(input);
