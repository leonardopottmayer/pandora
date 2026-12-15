using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.UploadLibraryFile;

/// <param name="FolderId">Null: the library's root.</param>
public sealed record UploadLibraryFileInput(Guid UserId, Guid? FolderId, string? FileName, string? ContentType, byte[] Content);

/// <summary>Adds a file to the library from the library page.</summary>
[RequiresPermission(FilesPermissions.Library.Create)]
public sealed class UploadLibraryFileCommand(UploadLibraryFileInput input)
    : CommandBase<UploadLibraryFileInput, LibraryFileDto>(input);
