using Pottmayer.Pandora.Modules.Channels.Application.Dtos;
using Pottmayer.Tars.Web.Realtime.Abstractions;

namespace Pottmayer.Pandora.Modules.Channels.Application.AppNotifications;

/// <summary>
/// What the user's open tabs hear about the bell, over the event stream (<c>/api/v1/events</c>). Every
/// message carries the unread count, so a tab never has to ask for it.
/// </summary>
public sealed class AppNotificationPush(IRealtimePublisher publisher)
{
    /// <summary>A notification was created or changed (a process step, its end).</summary>
    public const string Changed = "notifications.changed";

    /// <summary>Notifications were read; <c>ids</c> null means all of them.</summary>
    public const string Read = "notifications.read";

    public const string Deleted = "notifications.deleted";

    public Task ChangedAsync(Guid userId, AppNotificationDto notification, int unread, CancellationToken ct) =>
        publisher.PublishAsync(Target(userId), Changed, new { notification, unread }, cancellationToken: ct);

    public Task ReadAsync(Guid userId, IReadOnlyList<Guid>? ids, int unread, CancellationToken ct) =>
        publisher.PublishAsync(Target(userId), Read, new { ids, unread }, cancellationToken: ct);

    public Task DeletedAsync(Guid userId, Guid id, int unread, CancellationToken ct) =>
        publisher.PublishAsync(Target(userId), Deleted, new { id, unread }, cancellationToken: ct);

    private static RealtimeTarget Target(Guid userId) => RealtimeTarget.ForUser(userId.ToString());
}
