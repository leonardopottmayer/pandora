using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.EditComment;

/// <param name="Body">A block document.</param>
public sealed record EditCommentInput(Guid UserId, string ItemKey, Guid CommentId, string Body);

/// <summary>Changes the text of a comment. Only its author can.</summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class EditCommentCommand(EditCommentInput input) : CommandBase<EditCommentInput, CommentDto>(input);
