using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateFolder;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteFolder;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.MoveBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.MoveFolder;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameFolder;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetFolders;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Mcp;

/// <summary>The folders the user keeps boards in, as MCP tools.</summary>
[McpServerToolType]
public sealed class FolderTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "whiteboards_list_folders", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's board folders, flat, by name; parentId (null at the root) gives the tree. whiteboards_list_boards gives each board's folderId.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<IReadOnlyList<FolderDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetFoldersQuery(new GetFoldersInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_create_folder", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a board folder inside parentId, or at the root when left out.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Create)]
    public async Task<FolderDto> CreateAsync(string name, Guid? parentId = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateFolderCommand(new CreateFolderInput(UserId, name, parentId)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_rename_folder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a board folder.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<FolderDto> RenameAsync(Guid id, string name, CancellationToken ct = default) =>
        (await sender.Send(new RenameFolderCommand(new RenameFolderInput(UserId, id, name)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_move_folder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves a board folder, with what it holds, into parentId, or to the root when left out; not into itself or one of its own.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<FolderDto> MoveAsync(Guid id, Guid? parentId = null, CancellationToken ct = default) =>
        (await sender.Send(new MoveFolderCommand(new MoveFolderInput(UserId, id, parentId)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_delete_folder", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a board folder. Its boards and folders move to its parent; no board is deleted.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteFolderCommand(new DeleteFolderInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_move_board", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves a whiteboard into folderId, or to the root when left out.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardSummaryDto> MoveBoardAsync(Guid boardId, Guid? folderId = null, CancellationToken ct = default) =>
        (await sender.Send(new MoveBoardCommand(new MoveBoardInput(UserId, boardId, folderId)), ct)).Unwrap();
}
