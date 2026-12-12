using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateFolder;

public sealed record CreateFolderInput(Guid UserId, string Name, Guid? ParentId);
/// <summary>A new folder, at the root or inside <c>ParentId</c>.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Create)]
public sealed class CreateFolderCommand(CreateFolderInput input) : CommandBase<CreateFolderInput, FolderDto>(input);
