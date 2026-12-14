using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.RemoveTopicSource;

public sealed record RemoveTopicSourceInput(Guid UserId, Guid TopicId, Guid SourceId);

/// <summary>Unlinks a source. Cards made from its pages stay.</summary>
[RequiresPermission(StudyPermissions.Topics.Update)]
public sealed class RemoveTopicSourceCommand(RemoveTopicSourceInput input) : CommandBase<RemoveTopicSourceInput, bool>(input);
