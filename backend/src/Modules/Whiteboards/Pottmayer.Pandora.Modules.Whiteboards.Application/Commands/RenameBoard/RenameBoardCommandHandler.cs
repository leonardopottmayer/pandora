using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameBoard;

public sealed class RenameBoardCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<RenameBoardCommand, BoardSummaryDto>
{
    protected override async Task<Result<BoardSummaryDto>> HandleAsync(RenameBoardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var boards = ctx.AcquireRepository<IBoardRepository>();
            var board = await boards.FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<Board>.Failure([BoardErrors.NotFound]);
            if (board.Rename(input.Name, timeProvider) is { } error) return Result<Board>.Failure([error]);
            await boards.UpdateAsync(board, token);
            return Result<Board>.Success(board);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(BoardSummaryDto.From(result.Value!));
    }
}
