using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Persistence.Repositories;

public sealed class ProjectRepository(IDataContextAccessor accessor)
    : StandardRepository<Project, Guid>(accessor), IProjectRepository
{
    public Task<Project?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public async Task<IReadOnlyList<Project>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Queryable().Where(x => x.UserId == userId)
            .OrderBy(x => x.StartDate == null).ThenByDescending(x => x.StartDate).ThenBy(x => x.Name).ToListAsync(ct);

    public Task<bool> AnyForPositionAsync(Guid positionId, CancellationToken ct = default) =>
        Queryable().AnyAsync(x => x.PositionId == positionId, ct);
}
