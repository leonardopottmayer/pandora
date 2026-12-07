using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateLevel;

public sealed record UpdateLevelInput(Guid UserId, string Key, Guid LevelId, string Name);

/// <summary>Renames a backlog level.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateLevelCommand(UpdateLevelInput input) : CommandBase<UpdateLevelInput, BacklogLevelDto>(input);
