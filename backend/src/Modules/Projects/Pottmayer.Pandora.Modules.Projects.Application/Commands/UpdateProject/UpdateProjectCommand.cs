using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateProject;

public sealed record UpdateProjectInput(Guid UserId, string Key, string Name, string? Description);

/// <summary>Renames a project or changes its description. The key never changes: it is in every item's key.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateProjectCommand(UpdateProjectInput input) : CommandBase<UpdateProjectInput, ProjectDto>(input);
