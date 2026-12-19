using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteCompany;

public sealed record DeleteCompanyInput(Guid UserId, Guid CompanyId);

/// <summary>Deletes a company without positions; the linked Notes page stays.</summary>
[RequiresPermission(CareerPermissions.Companies.Delete)]
public sealed class DeleteCompanyCommand(DeleteCompanyInput input) : CommandBase<DeleteCompanyInput, bool>(input);
