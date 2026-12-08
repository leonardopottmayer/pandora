using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateLevel;

public sealed record CreateLevelInput(Guid UserId, string Key, string Name);

/// <summary>Adds a portfolio level right above the requirement level.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class CreateLevelCommand(CreateLevelInput input) : CommandBase<CreateLevelInput, BacklogLevelDto>(input);
