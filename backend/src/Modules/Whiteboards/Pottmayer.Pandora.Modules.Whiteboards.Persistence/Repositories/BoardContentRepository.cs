using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class BoardContentRepository(IDataContextAccessor accessor)
    : StandardRepository<BoardContent, Guid>(accessor), IBoardContentRepository
{
    public Task<BoardContent?> FindByBoardAsync(Guid boardId, CancellationToken ct = default) =>
        Set.AsNoTracking().FirstOrDefaultAsync(c => c.Id == boardId, ct);

    public async Task<int?> ReplaceAsync(
        Guid boardId, int expectedVersion, string document, DateTimeOffset at, VersionToKeep? keep = null,
        CancellationToken ct = default)
    {
        // One conditional UPDATE: the version check and the write cannot be split by another save. The copy into the
        // history, when asked, is in the same statement, so a refused save keeps nothing.
        var saved = keep is null
            ? DbContext.Database.SqlQuery<int>($"""
                UPDATE whiteboards.wbd002_board_content
                SET document = CAST({document} AS jsonb), version = version + 1, updated_at = {at}
                WHERE board_id = {boardId} AND version = {expectedVersion}
                RETURNING version AS "Value"
                """)
            : DbContext.Database.SqlQuery<int>($"""
                WITH kept AS (
                    INSERT INTO whiteboards.wbd007_board_version
                        (board_id, number, created_at, source, restored_from, item_count, document)
                    SELECT c.board_id,
                        COALESCE((SELECT max(v.number) FROM whiteboards.wbd007_board_version v WHERE v.board_id = c.board_id), 0) + 1,
                        {at}, CAST({keep.Source.Value} AS varchar), CAST({keep.RestoredFrom} AS bigint), b.item_count, c.document
                    FROM whiteboards.wbd002_board_content c
                    JOIN whiteboards.wbd001_board b ON b.id = c.board_id
                    WHERE c.board_id = {boardId} AND c.version = {expectedVersion}
                        AND c.document <> CAST({document} AS jsonb)
                    RETURNING number)
                UPDATE whiteboards.wbd002_board_content
                SET document = CAST({document} AS jsonb), version = version + 1, updated_at = {at}
                WHERE board_id = {boardId} AND version = {expectedVersion}
                RETURNING version AS "Value"
                """);
        return await saved.ToListAsync(ct) is [var version] ? version : null;
    }
}
