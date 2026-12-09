using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteBoardItems;

public sealed class DeleteBoardItemsCommandHandler(BoardDocumentEditor editor)
    : CommandHandlerBase<DeleteBoardItemsCommand, BoardItemsDeletedDto>
{
    protected override async Task<Result<BoardItemsDeletedDto>> HandleAsync(DeleteBoardItemsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await editor.EditAsync(input.UserId, input.BoardId, document => BoardItems.Delete(document, input.Ids), ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(new BoardItemsDeletedDto(result.Value.Value, result.Value.Version));
    }
}
