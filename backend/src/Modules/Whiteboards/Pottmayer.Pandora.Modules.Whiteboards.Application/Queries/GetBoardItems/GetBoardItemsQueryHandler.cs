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
            return (board, content);
        }, cancellationToken: ct);
        if (found.board is null || found.content is null) return Fail([BoardErrors.NotFound]);

        var document = (JsonObject)JsonNode.Parse(found.content.Document)!;
        var items = BoardDocument.Items(document).OfType<JsonObject>().Select(item => new BoardItemTextDto(
            Text(item["id"]), Text(item["type"]), item["shape"] is null ? null : Text(item["shape"]),
            Number(item["x"]), Number(item["y"]), Number(item["w"]), Number(item["h"]), Number(item["rotation"]),
            item["text"]?.DeepClone(), BoardText.PlainText(item["text"]),
            item["style"]?["fill"] is { } fill ? Text(fill) : null,
            item["style"]?["align"] is { } align ? Text(align) : null)).ToList();
        return Ok(new BoardItemsTextDto(found.board.Id, found.board.Name, found.content.Version, items));
    }

    private static string Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : string.Empty;

    private static double Number(JsonNode? node) => BoardDocument.IsNumber(node, out var d) ? d : 0;
}
