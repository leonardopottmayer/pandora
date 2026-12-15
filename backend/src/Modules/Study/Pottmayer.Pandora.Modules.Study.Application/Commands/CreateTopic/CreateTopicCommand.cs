using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.CreateTopic;

/// <param name="SchedulerKey">Null picks FSRS.</param>
/// <param name="ParentId">The topic it goes under; null for a top-level one.</param>
public sealed record CreateTopicInput(
    Guid UserId, string Name, string? Description, string? Icon, string? Color, int? NewCardsPerDay, int? ReviewsPerDay, string? SchedulerKey,
    Guid? ParentId = null);

[RequiresPermission(StudyPermissions.Topics.Create)]
public sealed class CreateTopicCommand(CreateTopicInput input) : CommandBase<CreateTopicInput, TopicDto>(input);
