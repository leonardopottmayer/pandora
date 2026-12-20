using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateSource;

public sealed record UpdateSourceInput(Guid UserId, Guid SourceId, Guid RadarId, string Name, SourceFilters Filters, string Delivery, int IntervalMinutes, bool Paused);

/// <summary>Changes a source's name, radar, filters, delivery and interval, or pauses and resumes it.</summary>
[RequiresPermission(RadarPermissions.Sources.Update)]
public sealed class UpdateSourceCommand(UpdateSourceInput input) : CommandBase<UpdateSourceInput, SourceDto>(input);
