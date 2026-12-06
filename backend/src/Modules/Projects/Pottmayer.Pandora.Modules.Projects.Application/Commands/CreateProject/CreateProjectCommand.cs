using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateProject;

public sealed record CreateProjectInput(Guid UserId, string Key, string Name, string? Description, string Template);

/// <summary>Creates a project from a template, with its own copy of the process; the creator becomes its admin.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Create)]
public sealed class CreateProjectCommand(CreateProjectInput input) : CommandBase<CreateProjectInput, ProjectDto>(input);
