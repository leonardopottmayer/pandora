using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.DeleteTopic;

public sealed record DeleteTopicInput(Guid UserId, Guid TopicId);

/// <summary>Deletes the topic with its sources, cards and review log. The Notes pages stay.</summary>
[RequiresPermission(StudyPermissions.Topics.Delete)]
public sealed class DeleteTopicCommand(DeleteTopicInput input) : CommandBase<DeleteTopicInput, bool>(input);
