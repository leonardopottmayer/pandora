using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Services;

/// <summary>
/// Applies an item-level change (agents) to a board's document: reads it, changes the tree, checks it and saves it
/// with the version it read. When a save from the web got there first it tries once more from a fresh read.
/// </summary>
public sealed class BoardDocumentEditor(IUnitOfWorkFactory factory, TimeProvider timeProvider)
{
    public async Task<Result<(T Value, int Version)>> EditAsync<T>(
        Guid userId, Guid boardId, Func<JsonObject, Result<T>> edit, CancellationToken ct)
    {
        Result<(T, int)> result = default!;
        for (var attempt = 0; attempt < 2; attempt++)
        {
            result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
            {
                var boards = ctx.AcquireRepository<IBoardRepository>();
                var contents = ctx.AcquireRepository<IBoardContentRepository>();
                var board = await boards.FindForUserAsync(boardId, userId, token);
                var content = board is null ? null : await contents.FindByBoardAsync(boardId, token);
                if (board is null || content is null) return Result<(T, int)>.Failure([BoardErrors.NotFound]);

                var document = (JsonObject)JsonNode.Parse(content.Document)!;
                var changed = edit(document);
                if (changed.IsFailure) return Result<(T, int)>.Failure([.. changed.Errors]);
                var problem = BoardDocument.Check(document);
                if (problem is not null) return Result<(T, int)>.Failure([problem]);

                // The state before an agent's change is kept, so it can be taken back (W8).
                var versions = ctx.AcquireRepository<IBoardVersionRepository>();
                var now = timeProvider.GetUtcNow();
                var keep = await BoardHistory.DueAsync(versions, boardId, BoardVersionSource.Agent, now, token);
                var version = await contents.ReplaceAsync(
                    boardId, content.Version, BoardDocument.Serialize(document), now, keep, token);
                if (version is null) return Result<(T, int)>.Failure([BoardErrors.VersionConflict]);
                if (keep is not null) await versions.PruneAsync(boardId, token);
                board.ContentSaved(BoardDocument.ItemCount(document), timeProvider);
                await boards.UpdateAsync(board, token);
                return Result<(T, int)>.Success((changed.Value!, version.Value));
            }, cancellationToken: ct);

            if (!result.IsFailure || result.Errors.All(e => e.Code != BoardErrors.VersionConflict.Code)) break;
        }

        return result;
    }
}
