using System.Text.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.EditBoardItems;

public sealed class EditBoardItemsCommandHandler(BoardDocumentEditor editor)
    : CommandHandlerBase<EditBoardItemsCommand, BoardItemsEditedDto>
{
    protected override async Task<Result<BoardItemsEditedDto>> HandleAsync(EditBoardItemsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        JsonArray? payload;
        try { payload = JsonNode.Parse(input.Payload) as JsonArray; }
        catch (JsonException) { payload = null; }
        if (payload is null) return Fail([BoardErrors.InvalidEdit("it must be a JSON array")]);

        Func<JsonObject, Result<string[]>> edit = input.Edit switch
        {
            BoardItemsEdit.Add => document => BoardEdits.Add(document, payload),
            BoardItemsEdit.Update => document => BoardEdits.Update(document, payload),
            _ => document => payload.Any(id => Json.AsString(id) is null)
                ? Result<string[]>.Failure([BoardErrors.InvalidEdit("ids must be strings")])
                : BoardEdits.Delete(document, [.. payload.Select(id => Json.AsString(id)!)]),
        };

        var result = await editor.EditAsync(input.UserId, input.BoardId, edit, ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(new BoardItemsEditedDto(result.Value.Value, result.Value.Version));
    }
}
