using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteFolder;

public sealed record DeleteFolderInput(Guid UserId, Guid FolderId);
/// <summary>Deletes a folder; its boards and folders move to its parent, nothing else is deleted.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class DeleteFolderCommand(DeleteFolderInput input) : CommandBase<DeleteFolderInput, bool>(input);
