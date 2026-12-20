using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.GetRadars;

public sealed record GetRadarsInput(Guid UserId);

/// <summary>The user's radars, in their order.</summary>
[RequiresPermission(RadarPermissions.Radars.Read)]
public sealed class GetRadarsQuery(GetRadarsInput input) : QueryBase<GetRadarsInput, IReadOnlyList<RadarDto>>(input);
