using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteLevel;

public sealed record DeleteLevelInput(Guid UserId, string Key, Guid LevelId);

/// <summary>Removes a portfolio level no item type uses.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class DeleteLevelCommand(DeleteLevelInput input) : CommandBase<DeleteLevelInput, bool>(input);
