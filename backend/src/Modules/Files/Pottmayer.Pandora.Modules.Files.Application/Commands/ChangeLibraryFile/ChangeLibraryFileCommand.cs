using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeLibraryFile;

/// <summary>What the user can change on a library file. Null fields stay as they are.</summary>
/// <param name="MoveTo">Set to move; <paramref name="ToRoot"/> true moves to the library's root.</param>
/// <param name="TagIds">The file's tags from now on, when set.</param>
public sealed record ChangeLibraryFileInput(
    Guid UserId,
    Guid FileId,
    string? Name = null,
    Guid? MoveTo = null,
    bool ToRoot = false,
    IReadOnlyList<Guid>? TagIds = null);

[RequiresPermission(FilesPermissions.Library.Update)]
public sealed class ChangeLibraryFileCommand(ChangeLibraryFileInput input)
    : CommandBase<ChangeLibraryFileInput, LibraryFileDto>(input);
