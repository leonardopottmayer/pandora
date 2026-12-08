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
        + "align: left, center or right.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "whiteboards_add_items", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds sticky notes and shapes to a whiteboard, on top of what is there; returns their ids. " + Values)]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardItemsAddedDto> AddAsync(Guid boardId, NewBoardItem[] items, CancellationToken ct = default) =>
        (await sender.Send(new AddBoardItemsCommand(new AddBoardItemsInput(UserId, boardId, items)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_update_items", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes items of a whiteboard by id: position, size, rotation (degrees), text, fill, stroke (shapes), shape or align. Fields left out stay as they are. " + Values)]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardVersionDto> UpdateAsync(Guid boardId, BoardItemChange[] changes, CancellationToken ct = default) =>
        (await sender.Send(new UpdateBoardItemsCommand(new UpdateBoardItemsInput(UserId, boardId, changes)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_delete_items", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes items from a whiteboard by id.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardVersionDto> DeleteAsync(Guid boardId, string[] ids, CancellationToken ct = default) =>
        (await sender.Send(new DeleteBoardItemsCommand(new DeleteBoardItemsInput(UserId, boardId, ids)), ct)).Unwrap();
}
