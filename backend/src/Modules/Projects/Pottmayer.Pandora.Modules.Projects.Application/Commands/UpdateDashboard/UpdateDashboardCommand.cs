using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateDashboard;

public sealed record UpdateDashboardInput(Guid UserId, string Key, Guid Id, string Name, bool IsShared, IReadOnlyList<DashboardWidget> Widgets);

/// <summary>Replaces a dashboard's name, sharing and widgets; only its owner may.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class UpdateDashboardCommand(UpdateDashboardInput input) : CommandBase<UpdateDashboardInput, DashboardDto>(input);
