using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.CreateTopic;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateTopic;

public sealed record UpdateTopicInput(Guid UserId, Guid TopicId, TopicSettingsInput Settings);

/// <summary>Changes a topic's search, plugins, filters, delivery, interval or radar, or pauses and resumes it.</summary>
[RequiresPermission(RadarPermissions.Sources.Update)]
public sealed class UpdateTopicCommand(UpdateTopicInput input) : CommandBase<UpdateTopicInput, TopicDto>(input);
