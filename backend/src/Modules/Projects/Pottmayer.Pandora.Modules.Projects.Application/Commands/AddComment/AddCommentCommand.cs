using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AddComment;

/// <param name="Body">A block document.</param>
public sealed record AddCommentInput(Guid UserId, string ItemKey, string Body);

/// <summary>Adds a comment to an item's discussion.</summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class AddCommentCommand(AddCommentInput input) : CommandBase<AddCommentInput, CommentDto>(input);
