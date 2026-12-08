using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UpdateBoardItems;

public sealed class UpdateBoardItemsCommandHandler(BoardDocumentEditor editor)
    : CommandHandlerBase<UpdateBoardItemsCommand, BoardVersionDto>
{
    protected override async Task<Result<BoardVersionDto>> HandleAsync(UpdateBoardItemsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await editor.EditAsync(input.UserId, input.BoardId, document =>
        {
            var error = BoardItems.Update(document, input.Changes);
            return error is null ? Result<bool>.Success(true) : Result<bool>.Failure([error]);
        }, ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(new BoardVersionDto(result.Value.Version));
    }
}
