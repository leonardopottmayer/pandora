using Pottmayer.Pandora.Modules.Admin.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Admin.Application.Commands.RevokeApiKey;

/// <param name="UserId">The administrator making the change.</param>
public sealed record RevokeApiKeyInput(Guid UserId, Guid ApiKeyId);

/// <summary>Revokes any account's API key; it stops working at once.</summary>
[RequiresPermission(AdminPermissions.Keys.Manage)]
public sealed class RevokeApiKeyCommand(RevokeApiKeyInput input)
    : CommandBase<RevokeApiKeyInput, bool>(input);
