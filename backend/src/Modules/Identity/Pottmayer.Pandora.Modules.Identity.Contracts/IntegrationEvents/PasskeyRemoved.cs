using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Contracts.IntegrationEvents;

/// <summary>
/// Published by Identity when a user removes a passkey, requesting that a security notice be sent.
/// Informational only (no token).
/// </summary>
[IntegrationEventName("identity.passkey-removed")]
public sealed record PasskeyRemoved(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid UserId,
    string Email,
    string Locale,
    string PasskeyName) : IIntegrationEvent;
