using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateLane;

public sealed record UpdateLaneInput(Guid UserId, string Key, Guid BoardId, Guid LaneId, string Name);

/// <summary>Renames a lane.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateLaneCommand(UpdateLaneInput input) : CommandBase<UpdateLaneInput, BoardDto>(input);
