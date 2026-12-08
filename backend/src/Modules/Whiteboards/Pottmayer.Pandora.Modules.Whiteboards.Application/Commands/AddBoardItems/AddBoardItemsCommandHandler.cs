using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.AddBoardItems;

public sealed class AddBoardItemsCommandHandler(BoardDocumentEditor editor)
    : CommandHandlerBase<AddBoardItemsCommand, BoardItemsAddedDto>
{
    protected override async Task<Result<BoardItemsAddedDto>> HandleAsync(AddBoardItemsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await editor.EditAsync(input.UserId, input.BoardId, document => BoardItems.Add(document, input.Items), ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(new BoardItemsAddedDto(result.Value.Value, result.Value.Version));
    }
}
