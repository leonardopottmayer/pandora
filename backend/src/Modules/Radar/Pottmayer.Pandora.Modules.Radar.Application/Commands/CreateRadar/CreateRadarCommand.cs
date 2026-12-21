using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.CreateRadar;

public sealed record CreateRadarInput(Guid UserId, RadarSettingsInput Settings);

/// <summary>Creates a radar at the end of the user's list.</summary>
[RequiresPermission(RadarPermissions.Radars.Create)]
public sealed class CreateRadarCommand(CreateRadarInput input) : CommandBase<CreateRadarInput, RadarDto>(input);
