using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.DeleteRadar;

public sealed record DeleteRadarInput(Guid UserId, Guid RadarId);

/// <summary>Archives a radar: it leaves the lists and its sources stop.</summary>
[RequiresPermission(RadarPermissions.Radars.Delete)]
public sealed class DeleteRadarCommand(DeleteRadarInput input) : CommandBase<DeleteRadarInput, bool>(input);
