using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateBoard;

public sealed record CreateBoardInput(Guid UserId, string Key, Guid BacklogLevelId, string Name);

/// <summary>Adds an extra kanban to a level, with the default columns of its types and a default lane.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class CreateBoardCommand(CreateBoardInput input) : CommandBase<CreateBoardInput, BoardDto>(input);
