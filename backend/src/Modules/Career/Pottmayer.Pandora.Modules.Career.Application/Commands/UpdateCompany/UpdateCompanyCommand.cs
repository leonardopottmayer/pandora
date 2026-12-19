using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateCompany;

public sealed record UpdateCompanyInput(Guid UserId, Guid CompanyId, string Name, string? Website, string? Location, Guid? NotesPageId);

/// <summary>Replaces a company's fields.</summary>
[RequiresPermission(CareerPermissions.Companies.Update)]
public sealed class UpdateCompanyCommand(UpdateCompanyInput input) : CommandBase<UpdateCompanyInput, CompanyDto>(input);
