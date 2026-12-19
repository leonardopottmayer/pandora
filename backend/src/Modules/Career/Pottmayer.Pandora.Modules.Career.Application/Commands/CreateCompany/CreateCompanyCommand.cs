using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateCompany;

public sealed record CreateCompanyInput(Guid UserId, string Name, string? Website, string? Location, Guid? NotesPageId);

/// <summary>Creates a company.</summary>
[RequiresPermission(CareerPermissions.Companies.Create)]
public sealed class CreateCompanyCommand(CreateCompanyInput input) : CommandBase<CreateCompanyInput, CompanyDto>(input);
