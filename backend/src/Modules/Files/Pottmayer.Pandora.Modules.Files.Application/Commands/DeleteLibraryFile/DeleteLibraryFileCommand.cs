using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.DeleteLibraryFile;

public sealed record DeleteLibraryFileInput(Guid UserId, Guid FileId);

/// <summary>
/// Deletes a library file and its bytes for good. Refused with <c>Files.LibraryFileInUse</c> while any
/// module reports a usage: the user removes it from where it is used first (spec D4).
/// </summary>
[RequiresPermission(FilesPermissions.Library.Delete)]
public sealed class DeleteLibraryFileCommand(DeleteLibraryFileInput input) : CommandBase<DeleteLibraryFileInput, bool>(input);
