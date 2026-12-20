using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.GetSources;

public sealed record GetSourcesInput(Guid UserId, Guid? RadarId);

/// <summary>The sources the user follows, of one radar or all.</summary>
[RequiresPermission(RadarPermissions.Sources.Read)]
public sealed class GetSourcesQuery(GetSourcesInput input) : QueryBase<GetSourcesInput, IReadOnlyList<SourceDto>>(input);
