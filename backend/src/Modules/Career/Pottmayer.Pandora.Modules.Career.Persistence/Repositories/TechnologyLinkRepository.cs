using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Persistence.Repositories;

public sealed class TechnologyLinkRepository(IDataContextAccessor accessor)
    : StandardRepository<TechnologyLink, Guid>(accessor), ITechnologyLinkRepository
{
    public async Task<IReadOnlyList<TechnologyLink>> ListForOwnersAsync(IReadOnlyCollection<Guid> ownerIds, CancellationToken ct = default) =>
        await Queryable()
            .Where(x => (x.PositionId != null && ownerIds.Contains(x.PositionId.Value))
                     || (x.ProjectId != null && ownerIds.Contains(x.ProjectId.Value))
                     || (x.LogEntryId != null && ownerIds.Contains(x.LogEntryId.Value))
                     || (x.AchievementId != null && ownerIds.Contains(x.AchievementId.Value)))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TechnologyLink>> ListForUserAsync(Guid userId, CancellationToken ct = default)
    {
        var technologies = DbContext.Set<Technology>().Where(t => t.UserId == userId).Select(t => t.Id);
        return await Queryable().Where(x => technologies.Contains(x.TechnologyId)).ToListAsync(ct);
    }
}
