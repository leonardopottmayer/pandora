using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.UpdateApiKey;

public sealed record UpdateApiKeyInput(
    Guid UserId, Guid ApiKeyId, string? Name, string? Access, IReadOnlyList<string>? Permissions, DateTimeOffset? ExpiresAt);

/// <summary>Changes a key's name, access, permissions and expiry. The secret stays: rotating is its own command.</summary>
public sealed class UpdateApiKeyCommand(UpdateApiKeyInput input)
    : CommandBase<UpdateApiKeyInput, ApiKeyDto>(input);
