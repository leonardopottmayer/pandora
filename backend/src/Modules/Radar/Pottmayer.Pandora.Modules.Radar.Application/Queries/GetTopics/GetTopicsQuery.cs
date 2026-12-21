using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.GetTopics;

public sealed record GetTopicsInput(Guid UserId, Guid? RadarId);

/// <summary>The user's search topics, of one radar or all.</summary>
[RequiresPermission(RadarPermissions.Sources.Read)]
public sealed class GetTopicsQuery(GetTopicsInput input) : QueryBase<GetTopicsInput, IReadOnlyList<TopicDto>>(input);
