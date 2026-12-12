using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.MoveBoard;

public sealed class MoveBoardCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<MoveBoardCommand, BoardSummaryDto>
{
    protected override async Task<Result<BoardSummaryDto>> HandleAsync(MoveBoardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            if (input.FolderId is { } folderId && (await ctx.AcquireRepository<IFolderRepository>().GetByIdAsync(folderId, token))?.UserId != input.UserId)
                return Result<BoardSummaryDto>.Failure([BoardErrors.FolderNotFound]);
            var boards = ctx.AcquireRepository<IBoardRepository>();
            var board = await boards.FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<BoardSummaryDto>.Failure([BoardErrors.NotFound]);
            board.MoveTo(input.FolderId);
            await boards.UpdateAsync(board, token);
            return Result<BoardSummaryDto>.Success(BoardSummaryDto.From(board));
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
