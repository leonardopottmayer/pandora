using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UploadAttachment;

public sealed record UploadAttachmentInput(Guid UserId, string ItemKey, string FileName, string ContentType, byte[] Content);

/// <summary>Attaches a file to an item (any type, up to 25 MB).</summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class UploadAttachmentCommand(UploadAttachmentInput input) : CommandBase<UploadAttachmentInput, AttachmentDto>(input);
