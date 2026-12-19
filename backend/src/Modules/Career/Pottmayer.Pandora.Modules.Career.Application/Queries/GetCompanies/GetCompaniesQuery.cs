using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetCompanies;

public sealed record GetCompaniesInput(Guid UserId);

/// <summary>The user's companies, by name.</summary>
[RequiresPermission(CareerPermissions.Companies.Read)]
public sealed class GetCompaniesQuery(GetCompaniesInput input) : QueryBase<GetCompaniesInput, IReadOnlyList<CompanyDto>>(input);
