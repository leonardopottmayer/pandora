using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.AddBoardItems;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteBoardItems;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UpdateBoardItems;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Mcp;

/// <summary>What is drawn on a whiteboard, item by item, as MCP tools.</summary>
[McpServerToolType]
public sealed class BoardItemTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Values =
        "Coordinates are board units (x to the right, y down; about pixels at 100% zoom). "
        + "type: sticky (200x200 by default) or shape (160x100). "
        + "shape: basic.rectangle, basic.rounded, basic.ellipse, basic.diamond, basic.triangle. "
        + "Colors: white, gray, black, yellow, orange, red, pink, purple, blue, cyan, green, lime, or #rrggbb. "
        + "text: a plain string (a line per paragraph) or rich-text blocks in Notes' format: paragraph, bulleted, "
        + "numbered (sub-items in children), runs { text, marks } (see pandora_guide(\"whiteboards\")). "
        + "align: left, center or right. "
        + "type connector: no x, y, w or h; from and to are each { item, anchor } (anchor auto, top, right, bottom, "
        + "left) or a free point { x, y }; routing straight, curved or elbow; label is text like the above; stroke, "
        + "strokeWidth (s, m, l), dash (solid, dashed, dotted), startArrow and endArrow (none, arrow, triangle, circle, "
        + "diamond).";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "whiteboards_add_items", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds sticky notes, shapes and connectors to a whiteboard, on top of what is there; returns their ids in the order sent. "
        + "Give an item a key and a connector of the same call can attach to it: from: { item: \"<key>\" }. " + Values)]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardItemsAddedDto> AddAsync(Guid boardId, NewBoardItem[] items, CancellationToken ct = default) =>
        (await sender.Send(new AddBoardItemsCommand(new AddBoardItemsInput(UserId, boardId, items)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_update_items", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes items of a whiteboard by id: position, size, rotation (degrees), text, fill, stroke, shape or align; for a connector, from, to, routing, label (empty removes it) and its line. Fields left out stay as they are. " + Values)]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardVersionDto> UpdateAsync(Guid boardId, BoardItemChange[] changes, CancellationToken ct = default) =>
        (await sender.Send(new UpdateBoardItemsCommand(new UpdateBoardItemsInput(UserId, boardId, changes)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_delete_items", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes items from a whiteboard by id, and the connectors attached to them; returns every id removed.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardItemsDeletedDto> DeleteAsync(Guid boardId, string[] ids, CancellationToken ct = default) =>
        (await sender.Send(new DeleteBoardItemsCommand(new DeleteBoardItemsInput(UserId, boardId, ids)), ct)).Unwrap();
}
