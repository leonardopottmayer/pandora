using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetPositions;

public sealed record GetPositionsInput(Guid UserId, Guid? CompanyId = null);

/// <summary>The user's positions, or one company's, newest first.</summary>
[RequiresPermission(CareerPermissions.Positions.Read)]
public sealed class GetPositionsQuery(GetPositionsInput input) : QueryBase<GetPositionsInput, IReadOnlyList<PositionDto>>(input);
