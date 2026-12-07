using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateProject;

/// <param name="NewKey">A new key, or null to keep it; the old key stays as an alias (ADR 0008).</param>
public sealed record UpdateProjectInput(Guid UserId, string Key, string Name, string? Description, string? NewKey = null);

/// <summary>Renames a project, changes its description or its key (admins).</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateProjectCommand(UpdateProjectInput input) : CommandBase<UpdateProjectInput, ProjectDto>(input);
