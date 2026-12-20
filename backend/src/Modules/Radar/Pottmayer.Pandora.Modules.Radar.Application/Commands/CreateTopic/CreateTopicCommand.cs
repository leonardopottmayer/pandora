using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.CreateTopic;

public sealed record TopicSettingsInput(
    Guid RadarId, string Query, string? Language, IReadOnlyList<string> Plugins, SourceFilters? Filters, string Delivery = "digest",
    int IntervalMinutes = Topic.DefaultInterval, bool Paused = false);

public sealed record CreateTopicInput(Guid UserId, TopicSettingsInput Settings);

/// <summary>Starts a search topic in a radar (R4); it runs at the next fetch tick.</summary>
[RequiresPermission(RadarPermissions.Sources.Create)]
public sealed class CreateTopicCommand(CreateTopicInput input) : CommandBase<CreateTopicInput, TopicDto>(input);
