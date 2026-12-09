using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SetBoardArchived;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardItems;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoards;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Mcp;

/// <summary>The user's whiteboards, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class BoardTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "whiteboards_list_boards", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's whiteboards, the last edited first. Archived boards only when archived is true.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<IReadOnlyList<BoardSummaryDto>> ListAsync(bool archived = false, CancellationToken ct = default) =>
        (await sender.Send(new GetBoardsQuery(new GetBoardsInput(UserId, archived)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_get_board", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a board's items: id, type, shape, position (x, y), size (w, h), rotation, text (rich-text blocks, and plainText), fill and align; connectors have no position or size but from, to, routing, style and label (and plainLabel); groups have no position either; parent names the frame or group an item is in; frames have a title. Read pandora_guide(\"whiteboards\") before drawing.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<BoardItemsTextDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetBoardItemsQuery(new GetBoardItemsInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_create_board", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates an empty whiteboard. Returns its id (the document comes back empty).")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Create)]
    public async Task<BoardSummaryDto> CreateAsync(string name, CancellationToken ct = default)
    {
        var board = (await sender.Send(new CreateBoardCommand(new CreateBoardInput(UserId, name)), ct)).Unwrap();
        return new BoardSummaryDto(board.Id, board.Name, board.Archived, board.ItemCount, board.CreatedAt, board.UpdatedAt);
    }

    [McpServerTool(Name = "whiteboards_rename_board", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a whiteboard.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardSummaryDto> RenameAsync(Guid id, string name, CancellationToken ct = default) =>
        (await sender.Send(new RenameBoardCommand(new RenameBoardInput(UserId, id, name)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_archive_board", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives a whiteboard: it leaves the list and keeps everything drawn on it.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardSummaryDto> ArchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetBoardArchivedCommand(new SetBoardArchivedInput(UserId, id, true)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_unarchive_board", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Brings an archived whiteboard back to the list.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardSummaryDto> UnarchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetBoardArchivedCommand(new SetBoardArchivedInput(UserId, id, false)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_delete_board", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a whiteboard and everything on it for good. Prefer whiteboards_archive_board to keep it.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteBoardCommand(new DeleteBoardInput(UserId, id)), ct)).Unwrap();
}
