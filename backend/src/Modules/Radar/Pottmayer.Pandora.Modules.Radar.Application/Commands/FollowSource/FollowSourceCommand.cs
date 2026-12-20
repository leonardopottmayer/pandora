using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.FollowSource;

public sealed record FollowSourceInput(Guid UserId, Guid RadarId, string Plugin, IReadOnlyDictionary<string, string> Values, SourceFilters? Filters, string Delivery, int IntervalMinutes);

/// <summary>Follows a source in a radar and fetches it once, so its latest items show at once.</summary>
[RequiresPermission(RadarPermissions.Sources.Create)]
public sealed class FollowSourceCommand(FollowSourceInput input) : CommandBase<FollowSourceInput, SourceDto>(input);
