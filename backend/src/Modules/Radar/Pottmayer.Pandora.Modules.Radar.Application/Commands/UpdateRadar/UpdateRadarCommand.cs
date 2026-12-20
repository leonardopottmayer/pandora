using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateRadar;

public sealed record UpdateRadarInput(Guid UserId, Guid RadarId, RadarSettingsInput Settings);

/// <summary>Changes a radar's name, profile, words, thresholds and digest.</summary>
[RequiresPermission(RadarPermissions.Radars.Update)]
public sealed class UpdateRadarCommand(UpdateRadarInput input) : CommandBase<UpdateRadarInput, RadarDto>(input);
