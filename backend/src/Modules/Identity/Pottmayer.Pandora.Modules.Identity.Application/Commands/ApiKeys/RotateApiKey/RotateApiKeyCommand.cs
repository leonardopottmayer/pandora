using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.RotateApiKey;

public sealed record RotateApiKeyInput(Guid UserId, Guid ApiKeyId);

/// <summary>Gives a key a new secret, returned once; the old one fails from now on. Name, permissions and log stay.</summary>
public sealed class RotateApiKeyCommand(RotateApiKeyInput input)
    : CommandBase<RotateApiKeyInput, ApiKeySecretDto>(input);
