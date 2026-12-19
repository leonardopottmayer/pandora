using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateProject;

public sealed record CreateProjectInput(Guid UserId, Guid? PositionId, string Name, string? Context, string? Role, string? Summary, string? Impact, DateOnly? StartDate, DateOnly? EndDate, string? Url, string? RepositoryUrl, Guid? NotesPageId, IReadOnlyList<Guid>? TechnologyIds);

/// <summary>Creates a project inside one of the user's positions, or a personal one without a position.</summary>
[RequiresPermission(CareerPermissions.Projects.Create)]
public sealed class CreateProjectCommand(CreateProjectInput input) : CommandBase<CreateProjectInput, ProjectDto>(input);
