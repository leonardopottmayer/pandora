using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetTechnologies;

public sealed record GetTechnologiesInput(Guid UserId);

/// <summary>The user's technologies by name, each with where it was used and for how many months.</summary>
[RequiresPermission(CareerPermissions.Technologies.Read)]
public sealed class GetTechnologiesQuery(GetTechnologiesInput input) : QueryBase<GetTechnologiesInput, IReadOnlyList<TechnologyDto>>(input);
