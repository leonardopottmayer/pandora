using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteLane;

public sealed record DeleteLaneInput(Guid UserId, string Key, Guid BoardId, Guid LaneId);

/// <summary>Deletes a lane other than the default one; its cards go to the default lane, in the same columns.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class DeleteLaneCommand(DeleteLaneInput input) : CommandBase<DeleteLaneInput, BoardDto>(input);
