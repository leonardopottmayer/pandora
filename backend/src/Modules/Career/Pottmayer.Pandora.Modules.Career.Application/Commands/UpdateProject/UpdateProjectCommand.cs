using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateProject;

public sealed record UpdateProjectInput(Guid UserId, Guid ProjectId, Guid? PositionId, string Name, string? Context, string? Role, string? Summary, string? Impact, DateOnly? StartDate, DateOnly? EndDate, string? Url, string? RepositoryUrl, Guid? NotesPageId, IReadOnlyList<Guid>? TechnologyIds);

/// <summary>Replaces a project's fields and technologies; it may move to another position or become personal.</summary>
[RequiresPermission(CareerPermissions.Projects.Update)]
public sealed class UpdateProjectCommand(UpdateProjectInput input) : CommandBase<UpdateProjectInput, ProjectDto>(input);
