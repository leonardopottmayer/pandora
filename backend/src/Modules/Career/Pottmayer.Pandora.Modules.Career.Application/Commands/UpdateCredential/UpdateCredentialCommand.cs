using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateCredential;

public sealed record UpdateCredentialInput(Guid UserId, Guid CredentialId, string Kind, string Title, string? Institution, string? Level, DateOnly? StartDate, DateOnly? EndDate, string? Url, string? Details);

/// <summary>Replaces a credential's fields.</summary>
[RequiresPermission(CareerPermissions.Credentials.Update)]
public sealed class UpdateCredentialCommand(UpdateCredentialInput input) : CommandBase<UpdateCredentialInput, CredentialDto>(input);
