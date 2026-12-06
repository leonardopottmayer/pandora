using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteAttachment;

public sealed record DeleteAttachmentInput(Guid UserId, string ItemKey, Guid AttachmentId);

/// <summary>Removes an attachment and its bytes.</summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class DeleteAttachmentCommand(DeleteAttachmentInput input) : CommandBase<DeleteAttachmentInput, bool>(input);
