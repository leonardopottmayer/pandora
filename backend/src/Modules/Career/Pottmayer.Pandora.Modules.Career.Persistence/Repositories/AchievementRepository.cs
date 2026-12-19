using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Persistence.Repositories;

public sealed class AchievementRepository(IDataContextAccessor accessor)
    : StandardRepository<Achievement, Guid>(accessor), IAchievementRepository
{
    public Task<Achievement?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public async Task<IReadOnlyList<Achievement>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Queryable().Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public async Task<ILookup<Guid, Guid>> SourcesAsync(IReadOnlyCollection<Guid> achievementIds, CancellationToken ct = default) =>
        (await DbContext.Set<AchievementSource>().Where(s => achievementIds.Contains(s.AchievementId)).ToListAsync(ct))
            .ToLookup(s => s.AchievementId, s => s.LogEntryId);

    public async Task ReplaceSourcesAsync(Guid achievementId, IReadOnlyCollection<Guid> logEntryIds, CancellationToken ct = default)
    {
        var set = DbContext.Set<AchievementSource>();
        var current = await set.Where(s => s.AchievementId == achievementId).ToListAsync(ct);
        set.RemoveRange(current.Where(s => !logEntryIds.Contains(s.LogEntryId)));
        set.AddRange(logEntryIds.Except(current.Select(s => s.LogEntryId)).Select(id => AchievementSource.Create(achievementId, id)));
    }
}
