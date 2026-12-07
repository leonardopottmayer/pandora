using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DuplicateDashboard;

public sealed record DuplicateDashboardInput(Guid UserId, string Key, Guid Id);

/// <summary>Copies a dashboard the caller sees into a personal one with (copy) after its name, numbered when taken.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class DuplicateDashboardCommand(DuplicateDashboardInput input) : CommandBase<DuplicateDashboardInput, DashboardDto>(input);
