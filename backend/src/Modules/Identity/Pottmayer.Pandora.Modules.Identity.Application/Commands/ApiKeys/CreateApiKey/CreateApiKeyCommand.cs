using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.CreateApiKey;

public sealed record CreateApiKeyInput(
    Guid UserId, string? Name, string? Kind, string? Access, IReadOnlyList<string>? Permissions, DateTimeOffset? ExpiresAt);

/// <summary>Creates an agent or integration key for the signed-in user and returns its secret once.</summary>
public sealed class CreateApiKeyCommand(CreateApiKeyInput input)
    : CommandBase<CreateApiKeyInput, ApiKeySecretDto>(input);
