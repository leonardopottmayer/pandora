using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateDashboard;

public sealed record CreateDashboardInput(Guid UserId, string Key, string Name, bool IsShared, IReadOnlyList<DashboardWidget> Widgets);

/// <summary>Creates a dashboard for the caller; its widgets are checked against the project.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class CreateDashboardCommand(CreateDashboardInput input) : CommandBase<CreateDashboardInput, DashboardDto>(input);
