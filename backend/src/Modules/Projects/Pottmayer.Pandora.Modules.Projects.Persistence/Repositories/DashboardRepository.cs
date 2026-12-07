using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class DashboardRepository(IDataContextAccessor accessor)
    : StandardRepository<Dashboard, Guid>(accessor), IDashboardRepository
{
    public async Task<IReadOnlyList<Dashboard>> ListVisibleAsync(Guid projectId, Guid userId, CancellationToken ct = default) =>
        await Set.AsNoTracking()
                 .Where(d => d.ProjectId == projectId && (d.OwnerId == userId || d.IsShared))
                 .OrderBy(d => d.Name)
                 .ToListAsync(ct);

    public Task<Dashboard?> FindVisibleAsync(Guid projectId, Guid userId, Guid id, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(d => d.Id == id && d.ProjectId == projectId && (d.OwnerId == userId || d.IsShared), ct);

    public Task<bool> NameTakenAsync(Guid projectId, Guid ownerId, string name, Guid? exceptId, CancellationToken ct = default)
    {
        var lower = name.Trim().ToLower();
        return Set.AnyAsync(d => d.ProjectId == projectId && d.OwnerId == ownerId && d.Id != exceptId && d.Name.ToLower() == lower, ct);
    }
}
