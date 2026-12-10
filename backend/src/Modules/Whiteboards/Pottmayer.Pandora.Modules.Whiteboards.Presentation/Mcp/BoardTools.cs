using System.ComponentModel;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.BoardVersions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SetBoardArchived;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.Templates;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UpdateBoardSettings;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.BoardPicture;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.BoardVersions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardItems;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoards;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.Templates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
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
    [Description("Lists the user's whiteboards, the last edited first (templates are not listed: whiteboards_list_templates). Archived boards only when archived is true.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<IReadOnlyList<BoardSummaryDto>> ListAsync(bool archived = false, CancellationToken ct = default) =>
        (await sender.Send(new GetBoardsQuery(new GetBoardsInput(UserId, archived)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_get_board", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a board's items: id, type, shape, position (x, y), size (w, h), rotation, text (rich-text blocks, and plainText), fill and align; connectors have no position or size but from, to, routing, style and label (and plainLabel); groups have no position either; parent names the frame or group an item is in; frames have a title; style as stored; locked when the user cannot move it by accident; link (a URL or item:<id>) and layer when set; a code block's code and language, a grid's cells, columns and header, a flip card's back and flipped (plainText covers them all). board holds the board's background, initial view and layers. With historyVersion (a number from whiteboards_list_versions), reads that earlier state instead; version stays the board's current one. Read pandora_guide(\"whiteboards\") before drawing.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<BoardItemsTextDto> GetAsync(Guid id, long? historyVersion = null, CancellationToken ct = default) =>
        (await sender.Send(new GetBoardItemsQuery(new GetBoardItemsInput(UserId, id, historyVersion)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_list_versions", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists a board's earlier states, newest first, 100 at a time (before: a number, for the next page). A state is kept when the web saves after 10 minutes without one, before every change an agent makes through these tools (unless one was kept in the last minute), before a restore (restoredFrom names the version restored), and by hand with a name; source says which (edit, agent, restore, named). The 100 newest unnamed ones are kept, named ones always.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<IReadOnlyList<BoardHistoryEntryDto>> ListVersionsAsync(Guid boardId, long? before = null, CancellationToken ct = default) =>
        (await sender.Send(new ListBoardVersionsQuery(new ListBoardVersionsInput(UserId, boardId, before)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_restore_version", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Makes an earlier state (number from whiteboards_list_versions) the board's document. The current state is kept first as a version, so a restore can be taken back the same way. Use it to undo changes an agent made: the version with source agent holds the board as it was before them. Returns the board's new version.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardVersionDto> RestoreVersionAsync(Guid boardId, long number, CancellationToken ct = default) =>
        (await sender.Send(new RestoreBoardVersionCommand(new RestoreBoardVersionInput(UserId, boardId, number, null)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_update_board_settings", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Sets a whiteboard's background (white, gray, black, yellow, orange, red, pink, purple, blue, cyan, green, lime, #rrggbb, or none to follow the app's theme) and its initial view: the board rectangle (x, y, w, h in board units) the web fits on the screen when the board opens. Left out, each stays as it is; clearView removes the view (the board then opens showing everything). lineJumps true draws a small jump where a connector crosses one below it. layers replaces the board's layers, the whole list in panel order: [{ id, name, hidden, locked }]; a layer is a named set of items (an item's layer field) that hides and locks together in the web, not a stacking level; the base layer, id base, holds items without a layer and takes only hidden and locked; items on a layer the list drops go to the base layer; an empty list removes them all.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardVersionDto> UpdateSettingsAsync(
        Guid boardId, string? background = null, BoardView? view = null, bool clearView = false, bool? lineJumps = null,
        BoardLayer[]? layers = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateBoardSettingsCommand(new UpdateBoardSettingsInput(UserId, boardId, background, view, clearView, lineJumps, layers)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_create_board", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a whiteboard, empty or from a template (templateId from whiteboards_list_templates). Returns its id.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Create)]
    public async Task<BoardSummaryDto> CreateAsync(string name, string? templateId = null, CancellationToken ct = default)
    {
        var board = (await sender.Send(new CreateBoardCommand(new CreateBoardInput(UserId, name, templateId)), ct)).Unwrap();
        return new BoardSummaryDto(board.Id, board.Name, board.Archived, board.ItemCount, board.CreatedAt, board.UpdatedAt);
    }

    [McpServerTool(Name = "whiteboards_get_board_picture", ReadOnly = true, OpenWorld = false)]
    [Description("A picture of the board (PNG), or of one frame of it (frameId), to see how it looks. It is the last one the web app took, after the user's edits: the text says which document version it shows; when the board changed since, it may be out of date. Fails when the board was never opened in the web app.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<IEnumerable<ContentBlock>> GetPictureAsync(Guid id, string? frameId = null, CancellationToken ct = default)
    {
        var picture = (await sender.Send(new GetBoardPictureQuery(new GetBoardPictureInput(UserId, id, frameId)), ct)).Unwrap();
        var stale = picture.PictureVersion < picture.CurrentVersion
            ? $" The board is now at version {picture.CurrentVersion}: edits made since are not in it."
            : string.Empty;
        return
        [
            ImageContentBlock.FromBytes(picture.Content, picture.ContentType),
            new TextContentBlock
            {
                Text = $"Picture of document version {picture.PictureVersion}, taken {picture.TakenAt:u}, covering x={picture.X:0.#}, y={picture.Y:0.#}, w={picture.W:0.#}, h={picture.H:0.#} (board units).{stale}",
            },
        ];
    }

    [McpServerTool(Name = "whiteboards_list_templates", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the templates a board can start from: the built-in ones (id a name, as kanban) and the user's own (id a board id; open, rename or delete them as boards).")]
    [RequiresPermission(WhiteboardsPermissions.Templates.Read)]
    public async Task<IReadOnlyList<BoardTemplateDto>> ListTemplatesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTemplatesQuery(new GetTemplatesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_save_as_template", OpenWorld = false, UseStructuredContent = true)]
    [Description("Copies a board into a new template of the user, named name (the board's when left out).")]
    [RequiresPermission(WhiteboardsPermissions.Templates.Create)]
    public async Task<BoardSummaryDto> SaveAsTemplateAsync(Guid id, string? name = null, CancellationToken ct = default) =>
        (await sender.Send(new SaveAsTemplateCommand(new SaveAsTemplateInput(UserId, id, name)), ct)).Unwrap();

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
