using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardItems;

public sealed class GetBoardItemsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetBoardItemsQuery, BoardItemsTextDto>
{
    protected override async Task<Result<BoardItemsTextDto>> HandleAsync(GetBoardItemsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var found = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            var content = board is null ? null : await ctx.AcquireRepository<IBoardContentRepository>().FindByBoardAsync(board.Id, token);
            var old = board is null || input.HistoryVersion is not { } number
                ? null
                : await ctx.AcquireRepository<IBoardVersionRepository>().FindAsync(board.Id, number, token);
            return (board, content, old);
        }, cancellationToken: ct);
        if (found.board is null || found.content is null) return Fail([BoardErrors.NotFound]);
        if (input.HistoryVersion is not null && found.old is null) return Fail([BoardErrors.VersionNotFound]);

        // An earlier state is read like the current one; Version stays the board's current one, the one a change names.
        var document = (JsonObject)JsonNode.Parse(found.old?.Document ?? found.content.Document)!;
        var items = BoardDocument.Items(document).OfType<JsonObject>().Select(Dto).ToList();
        return Ok(new BoardItemsTextDto(found.board.Id, found.board.Name, found.content.Version, items, document["board"]?.DeepClone()));
    }

    private static BoardItemTextDto Dto(JsonObject item)
    {
        var dto = Own(item);
        return dto with
        {
            Parent = BoardContainers.ParentOf(item),
            Title = item["title"] is { } title ? Text(title) : null,
            Order = item["order"] is { } order ? Number(order) : null,
            Locked = item["locked"] is JsonValue locked && locked.TryGetValue<bool>(out var isLocked) && isLocked ? true : null,
            TreeParent = BoardTrees.ParentOf(item),
            TreeLayout = item["treeLayout"] is { } layout ? Text(layout) : null,
            Collapsed = item["collapsed"] is JsonValue collapsed && collapsed.TryGetValue<bool>(out var isCollapsed) && isCollapsed ? true : null,
            Link = BoardDocument.AsString(item["link"]),
            Layer = BoardDocument.AsString(item["layer"]),
        };
    }

    private static BoardItemTextDto Own(JsonObject item)
    {
        var id = Text(item["id"]);
        if (BoardContainers.IsGroup(item))
            return new BoardItemTextDto(id, BoardContainers.Group, null, null, null, null, null, null, null, string.Empty, null, null);
        if (BoardConnectors.IsConnector(item))
            return new BoardItemTextDto(id, BoardConnectors.Type, null, null, null, null, null, null, null, string.Empty,
                null, null, item["from"]?.DeepClone(), item["to"]?.DeepClone(),
                item["routing"] is { } routing ? Text(routing) : "straight", item["style"]?.DeepClone(),
                item["label"]?.DeepClone(), item["label"] is null ? null : BoardText.PlainText(item["label"]),
                Waypoints: item["waypoints"]?.DeepClone());

        var dto = new BoardItemTextDto(id, Text(item["type"]), item["shape"] is null ? null : Text(item["shape"]),
            Number(item["x"]), Number(item["y"]), Number(item["w"]), Number(item["h"]), Number(item["rotation"]),
            item["text"]?.DeepClone(), BoardText.PlainTextWithSections(item["text"], item["sections"]),
            item["style"]?["fill"] is { } fill ? Text(fill) : null,
            item["style"]?["align"] is { } align ? Text(align) : null);
        if (BoardMedia.IsImage(item)) return dto with { Image = Text(item["image"]), Name = Text(item["name"]) };
        dto = dto with { Style = item["style"]?.DeepClone() };
        if (BoardMedia.IsPen(item)) return dto with { PointCount = (item["points"] as JsonArray)?.Count / 2 };
        if (BoardContainers.IsSwimlane(item))
            return dto with { Lanes = item["lanes"]?.DeepClone(), Direction = item["direction"] is { } d ? Text(d) : "horizontal" };
        if (BoardDocument.AsString(item["type"]) == BoardIcons.Type) return dto with { Icon = Text(item["icon"]) };
        if (BoardStructured.Is(BoardDocument.AsString(item["type"])))
            return dto with
            {
                PlainText = BoardStructured.PlainText(item),
                Code = BoardDocument.AsString(item["code"]),
                Language = BoardDocument.AsString(item["language"]),
                Cells = item["cells"]?.DeepClone(),
                Columns = item["columns"]?.DeepClone(),
                Header = item["header"] is JsonValue header && header.TryGetValue<bool>(out var isHeader) && isHeader ? true : null,
                Back = item["back"]?.DeepClone(),
                Flipped = item["flipped"] is JsonValue flipped && flipped.TryGetValue<bool>(out var isFlipped) && isFlipped ? true : null,
            };
        return dto with { Sections = item["sections"]?.DeepClone() };
    }

    private static string Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : string.Empty;

    private static double Number(JsonNode? node) => BoardDocument.IsNumber(node, out var d) ? d : 0;
}
