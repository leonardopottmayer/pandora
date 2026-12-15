using Pottmayer.Pandora.Modules.Identity.Contracts.IntegrationEvents;
using Pottmayer.Pandora.Modules.Channels.Application.Enqueue;
using Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;
using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Channels.Application.Subscribers;

/// <summary>
/// Maps Identity's <see cref="PasskeyRemoved"/> to the <c>passkey-removed</c> template and enqueues a
/// security notice (no token).
/// </summary>
public sealed class PasskeyRemovedHandler(NotificationEnqueuer enqueuer)
    : IIntegrationEventHandler<PasskeyRemoved>
{
    private static readonly TemplateKey Template = TemplateKey.Create("passkey-removed");

    public Task HandleAsync(PasskeyRemoved @event, CancellationToken cancellationToken = default)
    {
        var payload = new Dictionary<string, string>
        {
            ["userId"] = @event.UserId.ToString(),
            ["email"] = @event.Email,
            ["name"] = @event.PasskeyName
        };

        return enqueuer.EnqueueAsync(
            Channel.Email,
            @event.Email,
            Template,
            Locale.Normalize(@event.Locale),
            payload,
            @event.EventId,
            userId: @event.UserId,
            category: "identity.security",
            ct: cancellationToken);
    }
}
