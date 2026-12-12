using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.MoveFolder;

public sealed record MoveFolderInput(Guid UserId, Guid FolderId, Guid? ParentId);
/// <summary>Moves a folder, with what it holds, into another one or to the root (<c>ParentId</c> null).</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class MoveFolderCommand(MoveFolderInput input) : CommandBase<MoveFolderInput, FolderDto>(input);
