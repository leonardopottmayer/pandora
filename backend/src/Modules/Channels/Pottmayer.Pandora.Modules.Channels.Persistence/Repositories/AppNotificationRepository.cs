using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Channels.Persistence.Repositories;

public sealed class AppNotificationRepository(IDataContextAccessor accessor)
    : StandardRepository<AppNotification, Guid>(accessor), IAppNotificationRepository
{
    public async Task<IReadOnlyList<AppNotification>> GetPageAsync(
        Guid userId, DateTimeOffset? before, int take, CancellationToken ct = default) =>
        await Queryable()
            .Where(n => n.UserId == userId && (before == null || n.CreatedAt < before))
            .OrderByDescending(n => n.CreatedAt)
            .Take(take)
            .ToListAsync(ct);

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken ct = default) =>
        Queryable().CountAsync(n => n.UserId == userId && n.ReadAt == null, ct);

    public Task<AppNotification?> FindByIdForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, ct);

    public Task<AppNotification?> FindByProcessKeyAsync(Guid userId, string processKey, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(n => n.UserId == userId && n.ProcessKey == processKey, ct);

    public async Task<IReadOnlyList<AppNotification>> GetUnreadAsync(
        Guid userId, IReadOnlyCollection<Guid>? ids, CancellationToken ct = default) =>
        await Queryable()
            .Where(n => n.UserId == userId && n.ReadAt == null && (ids == null || ids.Contains(n.Id)))
            .ToListAsync(ct);
}
