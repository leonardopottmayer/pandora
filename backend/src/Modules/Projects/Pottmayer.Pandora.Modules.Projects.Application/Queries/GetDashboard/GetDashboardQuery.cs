using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetDashboard;

public sealed record GetDashboardInput(Guid UserId, string Key, Guid Id);

/// <summary>A dashboard the caller sees (their own or a shared one) with its widgets.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetDashboardQuery(GetDashboardInput input) : QueryBase<GetDashboardInput, DashboardDto>(input);
