using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetProjects;

public sealed record GetProjectsInput(Guid UserId, Guid? PositionId = null);

/// <summary>The user's projects, or one position's, newest first and undated last.</summary>
[RequiresPermission(CareerPermissions.Projects.Read)]
public sealed class GetProjectsQuery(GetProjectsInput input) : QueryBase<GetProjectsInput, IReadOnlyList<ProjectDto>>(input);
