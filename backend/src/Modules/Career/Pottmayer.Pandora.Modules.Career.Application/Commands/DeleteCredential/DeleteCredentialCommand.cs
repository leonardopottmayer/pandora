using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteCredential;

public sealed record DeleteCredentialInput(Guid UserId, Guid CredentialId);

/// <summary>Deletes a credential.</summary>
[RequiresPermission(CareerPermissions.Credentials.Delete)]
public sealed class DeleteCredentialCommand(DeleteCredentialInput input) : CommandBase<DeleteCredentialInput, bool>(input);
