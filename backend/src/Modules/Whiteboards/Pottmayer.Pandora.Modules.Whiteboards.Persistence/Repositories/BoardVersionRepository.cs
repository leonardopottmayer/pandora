using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class BoardVersionRepository(IDataContextAccessor accessor)
    : StandardRepository<BoardVersion, Guid>(accessor), IBoardVersionRepository
{
    public async Task<DateTimeOffset?> NewestAtAsync(Guid boardId, CancellationToken ct = default) =>
        await Set.Where(v => v.BoardId == boardId).OrderByDescending(v => v.Number)
            .Select(v => (DateTimeOffset?)v.CreatedAt).FirstOrDefaultAsync(ct);

    public async Task<long> KeepNamedAsync(Guid boardId, string name, DateTimeOffset at, CancellationToken ct = default) =>
        await DbContext.Database.SqlQuery<long>($"""
            INSERT INTO whiteboards.wbd007_board_version (board_id, number, created_at, source, name, item_count, document)
            SELECT c.board_id,
                COALESCE((SELECT max(v.number) FROM whiteboards.wbd007_board_version v WHERE v.board_id = c.board_id), 0) + 1,
                {at}, {BoardVersionSource.Named.Value}, {name}, b.item_count, c.document
            FROM whiteboards.wbd002_board_content c
            JOIN whiteboards.wbd001_board b ON b.id = c.board_id
            WHERE c.board_id = {boardId}
            RETURNING number AS "Value"
            """).ToListAsync(ct) is [var number] ? number : throw new InvalidOperationException($"Board {boardId} has no content.");

    public Task PruneAsync(Guid boardId, CancellationToken ct = default) =>
        DbContext.Database.ExecuteSqlInterpolatedAsync($"""
            DELETE FROM whiteboards.wbd007_board_version
            WHERE board_id = {boardId} AND name IS NULL AND number NOT IN (
                SELECT number FROM whiteboards.wbd007_board_version
                WHERE board_id = {boardId} AND name IS NULL
                ORDER BY number DESC LIMIT {BoardVersion.Kept})
            """, ct);

    public async Task<IReadOnlyList<BoardVersionSummary>> ListAsync(Guid boardId, long? before, int take, CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .Where(v => v.BoardId == boardId && (before == null || v.Number < before))
            .OrderByDescending(v => v.Number).Take(take)
            .Select(v => new BoardVersionSummary(v.Number, v.CreatedAt, v.Source, v.RestoredFrom, v.Name, v.ItemCount))
            .ToListAsync(ct);

    public Task<BoardVersion?> FindAsync(Guid boardId, long number, CancellationToken ct = default) =>
        Set.AsNoTracking().FirstOrDefaultAsync(v => v.BoardId == boardId && v.Number == number, ct);

    public async Task<bool> RenameAsync(Guid boardId, long number, string? name, CancellationToken ct = default) =>
        await Set.Where(v => v.BoardId == boardId && v.Number == number)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.Name, name), ct) == 1;
}
