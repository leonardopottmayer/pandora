using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class BoardImageRepository(IDataContextAccessor accessor)
    : StandardRepository<BoardImage, Guid>(accessor), IBoardImageRepository
{
    public Task<BoardImage?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId, ct);

    public async Task<IReadOnlyList<(Guid FileId, Guid BoardId, string BoardName)>> UsagesOfLibraryFilesAsync(
        Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default)
    {
        var ids = fileIds.ToArray();
        // ponytail: a text search of each document for the image id; an index of image items if boards grow large.
        var rows = await DbContext.Database.SqlQuery<UsageRow>($"""
            SELECT DISTINCT i.library_file_id AS "FileId", b.id AS "BoardId", b.name AS "BoardName"
            FROM whiteboards.wbd005_image i
            JOIN whiteboards.wbd001_board b ON b.user_id = i.user_id
            JOIN whiteboards.wbd002_board_content c ON c.board_id = b.id
            WHERE i.user_id = {userId} AND i.library_file_id = ANY({ids})
              AND c.document::text LIKE '%' || i.id::text || '%'
            """).ToListAsync(ct);
        return [.. rows.Select(r => (r.FileId, r.BoardId, r.BoardName))];
    }

    private sealed record UsageRow(Guid FileId, Guid BoardId, string BoardName);

    public async Task<IReadOnlyList<BoardImage>> ListForUserAsync(IReadOnlyCollection<Guid> ids, Guid userId, CancellationToken ct = default) =>
        await Set.AsNoTracking().Where(i => ids.Contains(i.Id) && i.UserId == userId).ToListAsync(ct);
}
