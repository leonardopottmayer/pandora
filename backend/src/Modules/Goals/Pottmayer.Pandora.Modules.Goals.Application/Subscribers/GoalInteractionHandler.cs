using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.AddEntry;
using Pottmayer.Pandora.Modules.Goals.Application.Reminders;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Subscribers;

/// <summary>
/// GO-19: a tap on a reminder button logs its value on the user's today. Only this module's buttons; a refused
/// entry (a day already checked, a goal deleted since) is a harmless no-op.
/// </summary>
public sealed class GoalInteractionHandler(ISender sender, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : IIntegrationEventHandler<InboundInteractionReceived>
{
    public async Task HandleAsync(InboundInteractionReceived @event, CancellationToken cancellationToken = default)
    {
        if (@event.OwnerModule != GoalButtonPayload.OwnerModule || @event.Action != GoalButtonPayload.LogAction
            || !GoalButtonPayload.TryParse(@event.Payload, out var goalId, out var value))
            return;

        var today = await timeZones.ResolveTodayAsync(@event.UserId, timeProvider.GetUtcNow(), cancellationToken);
        await sender.Send(new AddEntryCommand(new AddEntryInput(@event.UserId, goalId, today, null, value, null)), cancellationToken);
    }
}
