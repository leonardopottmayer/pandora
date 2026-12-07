using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateBoard;

/// <param name="CardFields">id, assignee, tags, storyPoints, remainingWork, childrenProgress, dueDate or custom field ids.</param>
public sealed record UpdateBoardInput(Guid UserId, string Key, Guid BoardId, string Name, IReadOnlyList<string> CardFields);

/// <summary>Renames a board and sets the fields its cards show.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateBoardCommand(UpdateBoardInput input) : CommandBase<UpdateBoardInput, BoardDto>(input);
