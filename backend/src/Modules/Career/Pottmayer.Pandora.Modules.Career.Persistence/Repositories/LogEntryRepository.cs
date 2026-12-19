using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Persistence.Repositories;

public sealed class LogEntryRepository(IDataContextAccessor accessor)
    : StandardRepository<LogEntry, Guid>(accessor), ILogEntryRepository
{
    public Task<LogEntry?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public async Task<IReadOnlyList<LogEntry>> ListForUserAsync(Guid userId, LogEntryFilter filter, CancellationToken ct = default)
    {
        var query = Queryable().Where(x => x.UserId == userId);
        if (filter.From is { } from) query = query.Where(x => x.OccurredOn >= from);
        if (filter.To is { } to) query = query.Where(x => x.OccurredOn <= to);
        if (filter.ProjectId is { } projectId) query = query.Where(x => x.ProjectId == projectId);
        if (filter.Kind is { } kind) query = query.Where(x => x.Kind == kind);
        return await query.OrderByDescending(x => x.OccurredOn).ThenByDescending(x => x.CreatedAt).ToListAsync(ct);
    }
}
