using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class SavedQueryRepository(IDataContextAccessor accessor)
    : StandardRepository<SavedQuery, Guid>(accessor), ISavedQueryRepository
{
    public async Task<IReadOnlyList<SavedQuery>> ListVisibleAsync(Guid projectId, Guid userId, CancellationToken ct = default) =>
        await Set.AsNoTracking()
                 .Where(q => q.ProjectId == projectId && (q.OwnerId == userId || q.IsShared))
                 .OrderBy(q => q.Name)
                 .ToListAsync(ct);

    public Task<SavedQuery?> FindVisibleAsync(Guid projectId, Guid userId, Guid id, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(q => q.Id == id && q.ProjectId == projectId && (q.OwnerId == userId || q.IsShared), ct);

    public Task<bool> NameTakenAsync(Guid projectId, Guid ownerId, string name, Guid? exceptId, CancellationToken ct = default)
    {
        var lower = name.Trim().ToLower();
        return Set.AnyAsync(q => q.ProjectId == projectId && q.OwnerId == ownerId && q.Id != exceptId && q.Name.ToLower() == lower, ct);
    }
}
