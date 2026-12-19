#nullable disable
using System.Linq.Expressions;
using Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.Query;

namespace Pottmayer.Pandora.Modules.Channels.Tests.Fakes;

/// <summary>In-memory <see cref="IAppNotificationRepository"/> for the bell's flows.</summary>
internal sealed class FakeAppNotificationRepository : IAppNotificationRepository
{
    public List<AppNotification> Items { get; } = [];

    public Task<IReadOnlyList<AppNotification>> GetPageAsync(Guid userId, DateTimeOffset? before, int take, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AppNotification>>(Items
            .Where(n => n.UserId == userId && (before == null || n.CreatedAt < before))
            .OrderByDescending(n => n.CreatedAt).Take(take).ToList());

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult(Items.Count(n => n.UserId == userId && n.ReadAt == null));

    public Task<AppNotification> FindByIdForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(n => n.Id == id && n.UserId == userId));

    public Task<AppNotification> FindByProcessKeyAsync(Guid userId, string processKey, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(n => n.UserId == userId && n.ProcessKey == processKey));

    public Task<IReadOnlyList<AppNotification>> GetUnreadAsync(Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AppNotification>>(Items
            .Where(n => n.UserId == userId && n.ReadAt == null && (ids == null || ids.Contains(n.Id))).ToList());

    public Task<AppNotification> AddAsync(AppNotification entity, CancellationToken ct = default)
    {
        Items.Add(entity);
        return Task.FromResult(entity);
    }

    public Task<AppNotification> UpdateAsync(AppNotification entity, CancellationToken ct = default) => Task.FromResult(entity);

    public Task<AppNotification> RemoveAsync(AppNotification entity, CancellationToken ct = default)
    {
        Items.Remove(entity);
        return Task.FromResult(entity);
    }

    // --- Unused IStandardRepository surface ---
    public Task<AppNotification> GetByIdAsync(Guid key, CancellationToken ct = default) => throw new NotImplementedException();
    public IQueryable<AppNotification> Queryable(Expression<Func<AppNotification, bool>> predicate = null) => throw new NotImplementedException();
    public Task<IEnumerable<AppNotification>> GetAsync(Expression<Func<AppNotification, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<IEnumerable<AppNotification>> GetAllAsync(CancellationToken ct = default) => throw new NotImplementedException();
    public Task AddRangeAsync(IEnumerable<AppNotification> entities, CancellationToken ct = default) => throw new NotImplementedException();
    public Task UpdateRangeAsync(IEnumerable<AppNotification> entities, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<AppNotification> RemoveByKeyAsync(Guid key, CancellationToken ct = default) => throw new NotImplementedException();
    public Task RemoveRangeAsync(IEnumerable<AppNotification> entities, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<bool> ExistsKeyAsync(Guid key, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<bool> ExistsAsync(Expression<Func<AppNotification, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<int> CountAsync(Expression<Func<AppNotification, bool>> predicate = null, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<bool> AnyAsync(Expression<Func<AppNotification, bool>> predicate = null, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<AppNotification> FirstOrDefaultAsync(Expression<Func<AppNotification, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<IEnumerable<AppNotification>> GetPagedAsync(int skip, int take, Expression<Func<AppNotification, bool>> predicate = null, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<DataQueryResult<AppNotification>> ExecuteQueryAsync(QueryParams queryParams, CancellationToken ct = default) => throw new NotImplementedException();
}
