using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateIteration;

/// <param name="DaysOff">The team's days off in the sprint.</param>
public sealed record UpdateIterationInput(
    Guid UserId, string Key, Guid IterationId, string Name, DateOnly? StartDate, DateOnly? EndDate, string? Goal,
    IReadOnlyList<DateOnly> DaysOff);

/// <summary>Sets an iteration's name, dates, goal and team days off; a started sprint keeps its dates.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateIterationCommand(UpdateIterationInput input) : CommandBase<UpdateIterationInput, IterationDto>(input);
