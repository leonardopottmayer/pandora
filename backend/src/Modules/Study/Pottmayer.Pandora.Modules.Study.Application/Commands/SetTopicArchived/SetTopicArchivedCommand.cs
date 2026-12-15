using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.SetTopicArchived;

public sealed record SetTopicArchivedInput(Guid UserId, Guid TopicId, bool Archived);

/// <summary>An archived topic keeps its cards but leaves Today.</summary>
[RequiresPermission(StudyPermissions.Topics.Update)]
public sealed class SetTopicArchivedCommand(SetTopicArchivedInput input) : CommandBase<SetTopicArchivedInput, TopicDto>(input);
