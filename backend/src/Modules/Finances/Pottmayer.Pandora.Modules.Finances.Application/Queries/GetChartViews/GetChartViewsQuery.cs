using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetChartViews;

public sealed record GetChartViewsInput(Guid UserId);

/// <summary>How the user wants each chart card drawn; cards never changed are absent.</summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetChartViewsQuery(GetChartViewsInput input) : QueryBase<GetChartViewsInput, IReadOnlyList<ChartViewDto>>(input);
