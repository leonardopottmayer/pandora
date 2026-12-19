using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateCredential;

public sealed record CreateCredentialInput(Guid UserId, string Kind, string Title, string? Institution, string? Level, DateOnly? StartDate, DateOnly? EndDate, string? Url, string? Details);

/// <summary>Adds an education, certification, course, language or award.</summary>
[RequiresPermission(CareerPermissions.Credentials.Create)]
public sealed class CreateCredentialCommand(CreateCredentialInput input) : CommandBase<CreateCredentialInput, CredentialDto>(input);
