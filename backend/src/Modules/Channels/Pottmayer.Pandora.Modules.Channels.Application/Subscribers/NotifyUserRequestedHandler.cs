using Pottmayer.Pandora.Modules.Channels.Application.AppNotifications;
using Pottmayer.Pandora.Modules.Channels.Application.Enqueue;
using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;
using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Channels.Application.Subscribers;

/// <summary>
/// The per-user delivery path. Resolves which channels a category goes out on (<see cref="DeliveryTargets"/>)
/// and fans out: one queued notification per email/Telegram target, all sharing a group id, and a row in the
/// bell for the app.
/// </summary>
/// <remarks>
/// This path only carries opt-in categories; security notifications take the enqueuer directly and never
/// reach here, so they are never suppressed.
/// </remarks>
public sealed class NotifyUserRequestedHandler(
    DeliveryTargets deliveryTargets,
    NotificationEnqueuer enqueuer,
    AppNotificationWriter appNotifications)
    : IIntegrationEventHandler<NotifyUserRequested>
{
    public async Task HandleAsync(NotifyUserRequested @event, CancellationToken cancellationToken = default)
    {
        var targets = await deliveryTargets.ResolveAsync(@event.UserId, @event.Category, @event.Channels, cancellationToken);

        // One group id across the fan-out, so the rows read as a single notification.
        var groupId = Guid.CreateVersion7();
        var templateKey = TemplateKey.Create(@event.TemplateKey);

        foreach (var target in targets)
        {
            if (target.Channel == Channel.App)
            {
                await appNotifications.WriteMessageAsync(
                    @event.UserId, @event.Category, @event.TemplateKey, @event.Locale, @event.Payload,
                    @event.CorrelationId, cancellationToken);
                continue;
            }

            await enqueuer.EnqueueAsync(
                target.Channel,
                target.Address,
                templateKey,
                Locale.Normalize(@event.Locale ?? target.Locale),
                @event.Payload,
                @event.CorrelationId,
                groupId: groupId,
                userId: @event.UserId,
                category: @event.Category,
                buttons: @event.Buttons,
                ct: cancellationToken);
        }
    }
}
