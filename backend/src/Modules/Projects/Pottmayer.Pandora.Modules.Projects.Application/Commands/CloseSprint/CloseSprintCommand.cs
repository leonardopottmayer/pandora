using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CloseSprint;

/// <param name="MoveTo">Another iteration of the project that is not closed; null sends the items to the backlog.</param>
public sealed record CloseSprintInput(Guid UserId, string Key, Guid IterationId, Guid? MoveTo);

/// <summary>
/// Closes a planned or active sprint for good. Its unfinished items (not completed, not removed) move to
/// <c>MoveTo</c>, each with a history entry; finished ones stay.
/// </summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class CloseSprintCommand(CloseSprintInput input) : CommandBase<CloseSprintInput, CloseSprintResultDto>(input);
