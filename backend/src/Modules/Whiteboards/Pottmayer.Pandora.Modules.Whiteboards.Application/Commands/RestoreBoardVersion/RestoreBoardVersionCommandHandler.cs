using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RestoreBoardVersion;

public sealed class RestoreBoardVersionCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<RestoreBoardVersionCommand, BoardVersionDto>
{
    protected override async Task<Result<BoardVersionDto>> HandleAsync(RestoreBoardVersionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var boards = ctx.AcquireRepository<IBoardRepository>();
            var contents = ctx.AcquireRepository<IBoardContentRepository>();
            var versions = ctx.AcquireRepository<IBoardVersionRepository>();
            var board = await boards.FindForUserAsync(input.BoardId, input.UserId, token);
            var content = board is null ? null : await contents.FindByBoardAsync(board.Id, token);
            if (board is null || content is null) return Result<int>.Failure([BoardErrors.NotFound]);
            var version = await versions.FindAsync(board.Id, input.Number, token);
            if (version is null) return Result<int>.Failure([BoardErrors.VersionNotFound]);

            var saved = await contents.ReplaceAsync(board.Id, input.ExpectedVersion ?? content.Version, version.Document,
                timeProvider.GetUtcNow(), new VersionToKeep(BoardVersionSource.Restore, version.Number), token);
            if (saved is null) return Result<int>.Failure([BoardErrors.VersionConflict]);
            await versions.PruneAsync(board.Id, token);
            board.ContentSaved(version.ItemCount, timeProvider);
            await boards.UpdateAsync(board, token);
            return Result<int>.Success(saved.Value);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(new BoardVersionDto(result.Value));
    }
}
