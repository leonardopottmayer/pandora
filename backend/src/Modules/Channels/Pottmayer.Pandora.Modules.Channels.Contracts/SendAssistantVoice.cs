using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Channels.Contracts;

/// <summary>
/// Asks Channels to deliver the assistant's reply as a voice note, after the <see cref="SendAssistantReply"/>
/// that carried its text. <see cref="Audio"/> is an OGG/Opus file (a tenth of a WAV, so it rides the outbox);
/// <see cref="Duration"/> shows before it is downloaded. Best-effort like the text. Broker-ready POCO.
/// </summary>
[IntegrationEventName("channels.send-assistant-voice")]
public sealed record SendAssistantVoice(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid UserId,
    string Bot,
    byte[] Audio,
    TimeSpan Duration) : IIntegrationEvent;
