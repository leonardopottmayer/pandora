using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.RevokeApiKey;

public sealed record RevokeApiKeyInput(Guid UserId, Guid ApiKeyId);

/// <summary>Revokes a key (and the device it belongs to, if any): it fails on its next request.</summary>
public sealed class RevokeApiKeyCommand(RevokeApiKeyInput input)
    : CommandBase<RevokeApiKeyInput, bool>(input);
