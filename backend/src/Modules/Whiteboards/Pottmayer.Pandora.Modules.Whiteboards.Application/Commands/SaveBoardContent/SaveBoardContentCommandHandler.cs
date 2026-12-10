using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveBoardContent;

public sealed class SaveBoardContentCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<SaveBoardContentCommand, BoardVersionDto>
{
    protected override async Task<Result<BoardVersionDto>> HandleAsync(SaveBoardContentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var parsed = BoardDocument.Parse(input.Document);
        if (parsed.IsFailure) return Fail([.. parsed.Errors]);
        var document = parsed.Value!;

        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var boards = ctx.AcquireRepository<IBoardRepository>();
            var board = await boards.FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<int>.Failure([BoardErrors.NotFound]);
            var versions = ctx.AcquireRepository<IBoardVersionRepository>();
            var now = timeProvider.GetUtcNow();
            var keep = await BoardHistory.DueAsync(versions, input.BoardId, BoardVersionSource.Edit, now, token);
            var version = await ctx.AcquireRepository<IBoardContentRepository>().ReplaceAsync(
                input.BoardId, input.Version, BoardDocument.Serialize(document), now, keep, token);
            if (version is null) return Result<int>.Failure([BoardErrors.VersionConflict]);
            if (keep is not null) await versions.PruneAsync(input.BoardId, token);
            board.ContentSaved(BoardDocument.ItemCount(document), timeProvider);
            await boards.UpdateAsync(board, token);
            return Result<int>.Success(version.Value);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(new BoardVersionDto(result.Value));
    }
}
