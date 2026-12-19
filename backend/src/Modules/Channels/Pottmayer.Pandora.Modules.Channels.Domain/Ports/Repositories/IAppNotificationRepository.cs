using Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;

public interface IAppNotificationRepository : IStandardRepository<AppNotification, Guid>
{
    /// <summary>The user's notifications, newest first, created before <paramref name="before"/> when given.</summary>
    Task<IReadOnlyList<AppNotification>> GetPageAsync(Guid userId, DateTimeOffset? before, int take, CancellationToken ct = default);

    Task<int> CountUnreadAsync(Guid userId, CancellationToken ct = default);

    Task<AppNotification?> FindByIdForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    Task<AppNotification?> FindByProcessKeyAsync(Guid userId, string processKey, CancellationToken ct = default);

    /// <summary>The user's unread notifications among <paramref name="ids"/>, or all of them when null.</summary>
    Task<IReadOnlyList<AppNotification>> GetUnreadAsync(Guid userId, IReadOnlyCollection<Guid>? ids, CancellationToken ct = default);
}
