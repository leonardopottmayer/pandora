using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.SuggestTopics;

/// <param name="ParentId">The topic to suggest subtopics for; null for the whole tree.</param>
public sealed record SuggestTopicsInput(Guid UserId, Guid? ParentId);

/// <summary>Asks the Assistant for 3 to 5 topics to study next, from the user's tree and progress. Creates nothing.</summary>
[RequiresPermission(StudyPermissions.Topics.Create)]
public sealed class SuggestTopicsCommand(SuggestTopicsInput input) : CommandBase<SuggestTopicsInput, IReadOnlyList<TopicSuggestionDto>>(input);
