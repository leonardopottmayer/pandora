using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteDashboard;

public sealed record DeleteDashboardInput(Guid UserId, string Key, Guid Id);

/// <summary>Deletes a dashboard: the caller's own, or as a project admin one someone shared.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class DeleteDashboardCommand(DeleteDashboardInput input) : CommandBase<DeleteDashboardInput, bool>(input);
