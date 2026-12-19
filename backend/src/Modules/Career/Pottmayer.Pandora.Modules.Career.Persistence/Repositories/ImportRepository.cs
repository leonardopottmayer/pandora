using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Persistence.Repositories;

public sealed class ImportRepository(IDataContextAccessor accessor)
    : StandardRepository<Import, Guid>(accessor), IImportRepository
{
    public Task<Import?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public async Task<IReadOnlyList<Import>> ListForUserAsync(Guid userId, int take, CancellationToken ct = default) =>
        await Queryable().Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAt).Take(take).ToListAsync(ct);

    public Task<Import?> NextQueuedAsync(CancellationToken ct = default) =>
        Queryable().Where(x => x.Status == ImportStatuses.Queued).OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Import>> ListStuckAsync(DateTimeOffset startedBefore, CancellationToken ct = default) =>
        await Queryable().Where(x => x.Status == ImportStatuses.Reading && x.StartedAt < startedBefore).ToListAsync(ct);
}
