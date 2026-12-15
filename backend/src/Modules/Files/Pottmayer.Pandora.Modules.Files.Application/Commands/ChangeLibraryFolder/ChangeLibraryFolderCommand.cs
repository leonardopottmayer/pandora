using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeLibraryFolder;

/// <summary>What can happen to a library folder.</summary>
public abstract record LibraryFolderChange
{
    public sealed record Create(string Name, Guid? ParentId) : LibraryFolderChange;

    public sealed record Rename(string Name) : LibraryFolderChange;

    /// <summary>Under another folder, or to the top (null). Refused when it would go under itself.</summary>
    public sealed record Move(Guid? ParentId) : LibraryFolderChange;

    /// <summary>Moves what the folder holds (subfolders and files) up a level, then removes it.</summary>
    public sealed record Delete : LibraryFolderChange;
}

/// <param name="FolderId">Ignored for <see cref="LibraryFolderChange.Create"/>.</param>
public sealed record ChangeLibraryFolderInput(Guid UserId, Guid? FolderId, LibraryFolderChange Change);

/// <summary>Creates, renames, moves or deletes a folder; answers it as it ends up, or as it was when deleted.</summary>
[RequiresPermission(FilesPermissions.Library.Update)]
public sealed class ChangeLibraryFolderCommand(ChangeLibraryFolderInput input)
    : CommandBase<ChangeLibraryFolderInput, LibraryFolderDto>(input);
