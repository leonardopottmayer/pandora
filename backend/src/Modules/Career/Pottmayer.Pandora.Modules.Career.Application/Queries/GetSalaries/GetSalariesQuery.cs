using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetSalaries;

public sealed record GetSalariesInput(Guid UserId, Guid? PositionId = null);

/// <summary>The user's salary history, or one position's, oldest first.</summary>
[RequiresPermission(CareerPermissions.Salaries.Read)]
public sealed class GetSalariesQuery(GetSalariesInput input) : QueryBase<GetSalariesInput, IReadOnlyList<SalaryDto>>(input);
