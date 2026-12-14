using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.WriteStarterPage;

/// <param name="FolderId">The Notes folder the page goes in; null for the user's default space.</param>
public sealed record WriteStarterPageInput(Guid UserId, Guid TopicId, Guid? FolderId);

/// <summary>
/// Has the Assistant write a first draft page for a topic, creates it in Notes (with the user's Notes
/// permissions) and adds it to the topic's sources. A provider failure creates nothing.
/// </summary>
[RequiresPermission(StudyPermissions.Topics.Update)]
public sealed class WriteStarterPageCommand(WriteStarterPageInput input) : CommandBase<WriteStarterPageInput, TopicSourceDto>(input);
