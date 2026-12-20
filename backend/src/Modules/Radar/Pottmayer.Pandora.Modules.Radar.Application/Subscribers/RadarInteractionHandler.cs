using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.MarkItem;
using Pottmayer.Pandora.Modules.Radar.Application.Delivery;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Application.Subscribers;

/// <summary>A 👍/👎 tap on a Radar notification becomes the item's feedback (§5.2). A gone item is a harmless no-op.</summary>
public sealed class RadarInteractionHandler(ISender sender) : IIntegrationEventHandler<InboundInteractionReceived>
{
    public async Task HandleAsync(InboundInteractionReceived @event, CancellationToken cancellationToken = default)
    {
        if (@event.OwnerModule != "radar" || !Guid.TryParse(@event.Payload, out var radarItemId)) return;
        var feedback = @event.Action switch
        {
            RadarMessages.FeedbackUp => ItemFeedback.Up,
            RadarMessages.FeedbackDown => ItemFeedback.Down,
            _ => null,
        };
        if (feedback is null) return;
        await sender.Send(new MarkItemCommand(new MarkItemInput(@event.UserId, radarItemId, feedback, false, null, null)), cancellationToken);
    }
}
