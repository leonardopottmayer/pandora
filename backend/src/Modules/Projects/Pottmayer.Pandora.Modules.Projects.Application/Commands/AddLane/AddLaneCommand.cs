using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AddLane;

public sealed record AddLaneInput(Guid UserId, string Key, Guid BoardId, string Name);

/// <summary>Adds a lane at the bottom of the board.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class AddLaneCommand(AddLaneInput input) : CommandBase<AddLaneInput, BoardDto>(input);
