using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.AddTopicSource;

/// <param name="Kind">folder or page.</param>
/// <param name="IncludeChildren">A folder's subfolders, or a page's sub-pages.</param>
public sealed record AddTopicSourceInput(Guid UserId, Guid TopicId, string Kind, Guid NotesId, bool IncludeChildren);

/// <summary>Links a Notes folder or page to the topic. It must exist and be readable now.</summary>
[RequiresPermission(StudyPermissions.Topics.Update)]
public sealed class AddTopicSourceCommand(AddTopicSourceInput input) : CommandBase<AddTopicSourceInput, TopicSourceDto>(input);
