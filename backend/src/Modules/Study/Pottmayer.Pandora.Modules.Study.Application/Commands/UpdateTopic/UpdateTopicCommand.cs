using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateTopic;

/// <param name="SchedulerKey">A different method replays every card's log through it (spec §4.1).</param>
public sealed record UpdateTopicInput(
    Guid UserId, Guid TopicId, string Name, string? Description, string? Icon, string? Color, int NewCardsPerDay, int ReviewsPerDay,
    string SchedulerKey, Guid? ParentId = null);

[RequiresPermission(StudyPermissions.Topics.Update)]
public sealed class UpdateTopicCommand(UpdateTopicInput input) : CommandBase<UpdateTopicInput, TopicDto>(input);
