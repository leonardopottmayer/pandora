using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UpdateBoardSettings;

public sealed class UpdateBoardSettingsCommandHandler(BoardDocumentEditor editor)
    : CommandHandlerBase<UpdateBoardSettingsCommand, BoardVersionDto>
{
    protected override async Task<Result<BoardVersionDto>> HandleAsync(UpdateBoardSettingsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await editor.EditAsync(input.UserId, input.BoardId, document =>
        {
            var problem = BoardStyle.SetBoard(document, input.Background, input.View, input.ClearView, input.LineJumps, input.Layers);
            return problem is null ? Result<bool>.Success(true) : Result<bool>.Failure([BoardErrors.InvalidDocument(problem)]);
        }, ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(new BoardVersionDto(result.Value.Version));
    }
}
