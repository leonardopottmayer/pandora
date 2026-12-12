using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameFolder;

public sealed record RenameFolderInput(Guid UserId, Guid FolderId, string Name);
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class RenameFolderCommand(RenameFolderInput input) : CommandBase<RenameFolderInput, FolderDto>(input);
