using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.StartSprint;

public sealed record StartSprintInput(Guid UserId, string Key, Guid IterationId);

/// <summary>Starts a planned sprint (an iteration with dates). Several sprints may be active at once.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class StartSprintCommand(StartSprintInput input) : CommandBase<StartSprintInput, IterationDto>(input);
