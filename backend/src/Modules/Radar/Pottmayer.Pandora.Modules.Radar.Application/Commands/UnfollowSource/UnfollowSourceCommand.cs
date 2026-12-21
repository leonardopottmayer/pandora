using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.UnfollowSource;

public sealed record UnfollowSourceInput(Guid UserId, Guid SourceId);

/// <summary>Stops following a source; the items it brought stay in the feed.</summary>
[RequiresPermission(RadarPermissions.Sources.Delete)]
public sealed class UnfollowSourceCommand(UnfollowSourceInput input) : CommandBase<UnfollowSourceInput, bool>(input);
