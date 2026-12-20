using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.DeleteTopic;

public sealed record DeleteTopicInput(Guid UserId, Guid TopicId);

/// <summary>Deletes a topic; the items it found stay in the feed.</summary>
[RequiresPermission(RadarPermissions.Sources.Delete)]
public sealed class DeleteTopicCommand(DeleteTopicInput input) : CommandBase<DeleteTopicInput, bool>(input);
