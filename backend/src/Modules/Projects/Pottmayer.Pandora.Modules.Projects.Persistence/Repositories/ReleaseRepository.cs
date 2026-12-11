using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class ReleaseRepository(IDataContextAccessor accessor) : StandardRepository<Release, Guid>(accessor), IReleaseRepository
{
    public async Task<IReadOnlyList<Release>> ListForProjectAsync(Guid projectId, CancellationToken ct = default) =>
        await Set.Where(r => r.ProjectId == projectId)
                 .OrderBy(r => r.TargetDate == null).ThenBy(r => r.TargetDate).ThenBy(r => r.Name)
                 .ToListAsync(ct);
}
