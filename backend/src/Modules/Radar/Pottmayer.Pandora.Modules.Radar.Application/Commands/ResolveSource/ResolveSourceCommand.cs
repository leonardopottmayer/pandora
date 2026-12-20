using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.ResolveSource;

public sealed record ResolveSourceInput(Guid UserId, string? Plugin, IReadOnlyDictionary<string, string> Values);

/// <summary>Turns what the user pasted into a source to follow, guessing the plugin when none is given.</summary>
[RequiresPermission(RadarPermissions.Sources.Create)]
public sealed class ResolveSourceCommand(ResolveSourceInput input) : CommandBase<ResolveSourceInput, ResolvedSourceDto>(input);
