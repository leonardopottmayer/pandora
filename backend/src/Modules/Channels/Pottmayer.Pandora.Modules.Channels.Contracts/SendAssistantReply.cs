using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Channels.Contracts;

/// <summary>
/// Asks Channels to deliver the assistant's reply straight to the user on the bot they are talking to.
/// Unlike <see cref="NotifyUserRequested"/> this is not a templated, preference-gated notification: it is
/// a plain message sent now, through the named bot, to the user's chat. Channels owns the transport — the
/// caller names the user and the bot, never an address. <see cref="Buttons"/> (e.g. Confirm / Cancel)
/// come back as <see cref="InboundInteractionReceived"/>, exactly like a notification's. Broker-ready POCO.
/// </summary>
[IntegrationEventName("channels.send-assistant-reply")]
public sealed record SendAssistantReply(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid UserId,
    string Bot,
    string Text,
    IReadOnlyList<NotificationButton>? Buttons = null) : IIntegrationEvent;
