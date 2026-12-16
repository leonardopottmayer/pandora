using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.CreateUploadLink;

/// <param name="FolderId">Where the file will go; null is the library's root.</param>
public sealed record CreateUploadLinkInput(Guid UserId, Guid? FolderId);

/// <summary>Issues a one-time link to send one file to the library (for agents, so the bytes skip the model).</summary>
[RequiresPermission(FilesPermissions.Library.Create)]
public sealed class CreateUploadLinkCommand(CreateUploadLinkInput input)
    : CommandBase<CreateUploadLinkInput, UploadLinkDto>(input);
