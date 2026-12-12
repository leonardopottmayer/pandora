using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.EditBoardItems;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.ImportDiagramToBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Mcp;

/// <summary>What is drawn on a whiteboard, item by item, in the document's own format, as MCP tools.</summary>
[McpServerToolType]
public sealed class BoardItemTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Undo =
        " The board's state before is kept as a version (source agent, at most one a minute): whiteboards_restore_version takes it back.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "whiteboards_add_items", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds items to a whiteboard, on top of what is there, in the document's format (pandora_guide(\"whiteboards\")): { id?, type, x, y, w, h, rotation?, z?, parent?, locked?, tree?, data }. id is generated when left out; give your own to connect or nest items of the same call. A plain string is taken where rich text goes (data.text, data.label). Returns the ids in the order sent." + Undo)]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardItemsEditedDto> AddAsync(
        Guid boardId, [Description("The items, as a JSON array.")] JsonElement items, CancellationToken ct = default) =>
        (await sender.Send(new EditBoardItemsCommand(new EditBoardItemsInput(UserId, boardId, BoardItemsEdit.Add, items.GetRawText())), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_update_items", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes items of a whiteboard by id: each change is { id, ...fields }. A field sent replaces the item's (null removes it, as parent: null); data and data.style are merged key by key the same way; type cannot change. Fields left out stay as they are." + Undo)]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardItemsEditedDto> UpdateAsync(
        Guid boardId, [Description("The changes, as a JSON array.")] JsonElement changes, CancellationToken ct = default) =>
        (await sender.Send(new EditBoardItemsCommand(new EditBoardItemsInput(UserId, boardId, BoardItemsEdit.Update, changes.GetRawText())), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_delete_items", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes items from a whiteboard by id, with what removed frames and groups hold, a removed tree node's branch, the connectors attached to anything removed and groups left empty; returns every id removed." + Undo)]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardItemsEditedDto> DeleteAsync(Guid boardId, string[] ids, CancellationToken ct = default) =>
        (await sender.Send(new EditBoardItemsCommand(new EditBoardItemsInput(UserId, boardId, BoardItemsEdit.Delete, JsonSerializer.Serialize(ids))), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_import_diagram", OpenWorld = false, UseStructuredContent = true)]
    [Description("Draws a diagram on a whiteboard from Mermaid code (flowchart/graph, sequenceDiagram, classDiagram, erDiagram) or a draw.io file's XML, laid out automatically. The items land with their top-left at x, y, or right of what the board holds when left out. Returns the new ids and warnings for what was left out." + Undo)]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<DiagramAddedDto> ImportAsync(
        Guid boardId, [Description("mermaid or drawio.")] DiagramFormat format, [Description("The Mermaid code or draw.io XML, up to 500 KB.")] string source,
        double? x = null, double? y = null, CancellationToken ct = default) =>
        (await sender.Send(new ImportDiagramToBoardCommand(new ImportDiagramToBoardInput(UserId, boardId, format, source, x, y)), ct)).Unwrap();
}
