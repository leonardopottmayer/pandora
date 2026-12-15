using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AttachLibraryFile;

public sealed record AttachLibraryFileInput(Guid UserId, string ItemKey, Guid LibraryFileId);

/// <summary>Attaches a file already in the user's library to an item, without copying it.</summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class AttachLibraryFileCommand(AttachLibraryFileInput input) : CommandBase<AttachLibraryFileInput, AttachmentDto>(input);
