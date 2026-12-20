using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.PreviewDigest;

public sealed record PreviewDigestInput(Guid UserId, Guid RadarId);

/// <summary>The digest a radar would send now (§5.2), without sending or marking anything.</summary>
[RequiresPermission(RadarPermissions.Items.Read)]
public sealed class PreviewDigestQuery(PreviewDigestInput input) : QueryBase<PreviewDigestInput, IReadOnlyList<FeedItemDto>>(input);
