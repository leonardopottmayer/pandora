using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Contracts.IntegrationEvents;

/// <summary>
/// Published by Identity when a user adds a passkey, requesting that a security notice be sent.
/// Informational only (no token).
/// </summary>
[IntegrationEventName("identity.passkey-added")]
public sealed record PasskeyAdded(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid UserId,
    string Email,
    string Locale,
    string PasskeyName) : IIntegrationEvent;
