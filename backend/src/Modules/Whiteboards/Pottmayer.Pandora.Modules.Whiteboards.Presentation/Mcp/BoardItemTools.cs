using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.AddBoardItems;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.AlignBoardItems;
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
        + "type: sticky (200x200 by default), shape or text (free text, no fill by default, 240 wide; its height follows its text). "
        + "shape: library.name, from whiteboards_list_shape_libraries (basic, flowchart, org, mindmap, bpmn, uml, er, dfd, vsm, ai), "
        + "which gives each shape's default size and colors; basic.rectangle by default. "
        + "sections: a shape's other texts by key, as { \"attributes\": \"id: int\nname: string\", \"methods\": \"save()\" } "
        + "for uml.class (the list gives each shape's keys); text is its name. "
        + "Colors: white, gray, black, yellow, orange, red, pink, purple, blue, cyan, green, lime, or #rrggbb. "
        + "text: a plain string (a line per paragraph) or rich-text blocks in Notes' format: paragraph, bulleted, "
        + "numbered (sub-items in children), runs { text, marks } (see pandora_guide(\"whiteboards\")). "
        + "align: left, center or right; valign: top, middle or bottom; font: sans, serif, mono or hand; fontSize: s, m, l, xl or "
        + "auto (a sticky note's default: the text shrinks to fit it); fillOpacity: 0.1 to 1, the fill only. "
        + "locked: true keeps the user from moving, editing or deleting the item in the web by accident (agents are not blocked). "
        + "type connector: no x, y, w or h; from and to are each { item, anchor } (anchor auto, top, right, bottom, "
        + "left) or a free point { x, y }; routing straight, curved or elbow; label is text like the above; stroke, "
        + "strokeWidth (s, m, l), dash (solid, dashed, dotted), startArrow and endArrow (none, arrow, triangle, circle, "
        + "diamond, triangle-open, diamond-open, circle-open, and crow's feet er-one, er-zero-one, er-many, er-one-many, "
        + "er-zero-many); waypoints bend it: a flat list x1, y1, x2, y2, ... of board points the line passes through "
        + "in order (up to 50; in update_items an empty list removes them, and a new routing drops them unless sent too). "
        + "type frame: a titled box (800x600 by default) drawn under everything, with title and fill (a color or none); "
        + "type swimlane: a titled pool (1200x600 by default) split into lanes, with title, direction (horizontal: lanes "
        + "are rows; vertical: columns), lanes [{ title, size }] (sizes relative to each other, 1 each by default) and "
        + "fill; items join it, or a lane, with parent (a lane is found by position); its parent can only be a frame. "
        + "type group: no x, y, w or h, its members make it; members lists items already on the board to put in it. An item joins a frame or group with parent (its id, or a "
        + "key of the same call); in update_items an empty parent takes it out. Positions stay board coordinates; moving "
        + "a frame moves what it holds. A frame has no parent; a connector's parent can only be a group. "
        + "type image: image is the id an upload returned (POST /api/v1.0/whiteboards/images, multipart file, with the "
        + "API key; see pandora_guide(\"whiteboards\")); w and h default to the image's size fit within 800, and one "
        + "of them alone keeps its proportions. "
        + "Trees (mind maps, org charts, work breakdowns): treeParent (an id, or a key of the same call) makes a sticky note, "
        + "shape or text a node under that one; the tree lays itself out from its root, so a node needs no x or y, and it "
        + "takes its parent's shape, size and style when not given (mindmap.root's children are mindmap.topic, theirs "
        + "mindmap.subtopic; each child of a mind map's root gets its own branch color as stroke). treeLayout on the root: "
        + "right (default), both or down (org charts; the default for org shapes). collapsed: true hides a node's "
        + "descendants. Siblings keep their order across the layout (by y, or by x for down): move one past another to "
        + "reorder. In update_items an empty treeParent takes a node out of its tree; deleting a node deletes its subtree. "
        + "type icon: a general icon or a technology logo, square (64 by default), with its label as text (under it); "
        + "icon is lucide:<name> (Lucide's names, as lucide:server, lucide:database, lucide:user) or simple:<name> (Simple "
        + "Icons' slugs, as simple:postgresql, simple:redis, simple:apachekafka, simple:docker; a few hundred technology "
        + "logos); an unknown name fails and the error lists close ones. A general icon's color is stroke (black by default), "
        + "a logo's is fill (its brand color by default; in update_items a new logo takes its own brand color). "
        + "link (any item with a box): a URL (https://, http://, mailto:) or item:<id> (or item:<key> of the same call), "
        + "another item of the board the web takes the view to; layer: the id of one of the board's layers "
        + "(whiteboards_update_board_settings), base or none for the base layer; in update_items an empty string removes either. "
        + "type code: a code block (480 wide; its height follows its lines): code (the source, up to 20,000 characters), "
        + "language (plaintext, bash, c, cpp, csharp, css, dockerfile, go, html, java, javascript, json, kotlin, markdown, php, "
        + "python, ruby, rust, sql, swift, typescript, yaml; the web colors it), lineNumbers true, codeTheme board (light or dark "
        + "with the board) or dark. type grid: a table (480 wide; rows grow with their text): title, cells as rows of cells, "
        + "each a plain string, rich-text blocks or { text, fill } (up to 50 rows and 20 columns; short rows are filled with "
        + "empty cells), columns the widths as proportions (equal when left out), header true (the default) tints the first "
        + "row; in update_items cells replaces them all. type card: a flip card (240x160) with text on its front and back on "
        + "its back (both text like the above), flipped true to show the back, fill and backFill (yellow by default). "
        + "type pen: a freehand stroke; points is a flat list x0, y0, x1, y1, ... from 0 to 1 relative to its box "
        + "(x, y, w, h all needed), stroke a color (black by default) and strokeWidth s, m or l.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "whiteboards_add_items", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds sticky notes, shapes, icons, code blocks, grids, flip cards, connectors, frames, swimlanes, groups, images and pen strokes to a whiteboard, on top of what is there; returns their ids in the order sent. "
        + "Give an item a key and a connector of the same call can attach to it (from: { item: \"<key>\" }), or an item join it (parent: \"<key>\"). " + Values)]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardItemsAddedDto> AddAsync(Guid boardId, NewBoardItem[] items, CancellationToken ct = default) =>
        (await sender.Send(new AddBoardItemsCommand(new AddBoardItemsInput(UserId, boardId, items)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_list_shape_libraries", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the shape libraries a board draws (basic, flowchart, org chart, mind map, BPMN, UML, ER, data flow, value stream, AI agents): each shape's name, default size, "
        + "text sections and colors; and the connector ends (UML, ER crow's feet, BPMN). Swimlanes are a type of their own (swimlane).")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public ShapeLibrariesDto ListShapeLibraries() => ShapeLibrariesDto.Current();

    [McpServerTool(Name = "whiteboards_update_items", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes items of a whiteboard by id: position, size, rotation (degrees), text, fill, stroke, shape, align, valign, font, fontSize, fillOpacity or locked; for a connector, from, to, routing, label (empty removes it), waypoints and its line; for a frame, its title; for a shape, sections (by key; an empty text removes one); for a swimlane, title, direction and lanes (replaced whole); for a pen stroke, points, stroke and strokeWidth; for an icon, icon; for a code block, code, language, lineNumbers and codeTheme; for a grid, title, cells (replaced whole), columns and header; for a flip card, text, back, flipped and backFill; parent, link and layer for any item. Fields left out stay as they are. " + Values)]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardVersionDto> UpdateAsync(Guid boardId, BoardItemChange[] changes, CancellationToken ct = default) =>
        (await sender.Send(new UpdateBoardItemsCommand(new UpdateBoardItemsInput(UserId, boardId, changes)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_align_items", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lines items of a whiteboard up by their boxes: left, center, right, top, middle or bottom (two or more items); "
        + "or spaces them evenly: distribute-horizontally or distribute-vertically (three or more; the first and last stay). "
        + "A frame or group moves with what it holds. Connectors follow their ends and cannot be aligned.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardVersionDto> AlignAsync(Guid boardId, string[] ids, string how, CancellationToken ct = default) =>
        (await sender.Send(new AlignBoardItemsCommand(new AlignBoardItemsInput(UserId, boardId, ids, how)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_delete_items", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes items from a whiteboard by id, what removed frames and groups hold, and the connectors attached to any of them; returns every id removed.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardItemsDeletedDto> DeleteAsync(Guid boardId, string[] ids, CancellationToken ct = default) =>
        (await sender.Send(new DeleteBoardItemsCommand(new DeleteBoardItemsInput(UserId, boardId, ids)), ct)).Unwrap();
}
