using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetDashboards;

public sealed record GetDashboardsInput(Guid UserId, string Key);

/// <summary>The caller's dashboards in the project and the ones others shared.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetDashboardsQuery(GetDashboardsInput input) : QueryBase<GetDashboardsInput, IReadOnlyList<DashboardSummaryDto>>(input);
