using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteComment;

public sealed record DeleteCommentInput(Guid UserId, string ItemKey, Guid CommentId);

/// <summary>Deletes a comment: its author or a project admin can. The row stays, without its text, so the thread keeps its shape.</summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class DeleteCommentCommand(DeleteCommentInput input) : CommandBase<DeleteCommentInput, bool>(input);
