using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.FetchSource;

public sealed record FetchSourceInput(Guid UserId, Guid SourceId);

/// <summary>Fetches a source now and returns how many items it added.</summary>
[RequiresPermission(RadarPermissions.Sources.Update)]
public sealed class FetchSourceCommand(FetchSourceInput input) : CommandBase<FetchSourceInput, int>(input);
