using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProjects;

public sealed record GetProjectsInput(Guid UserId, bool Archived);

/// <summary>The projects the user is a member of, by name.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetProjectsQuery(GetProjectsInput input) : QueryBase<GetProjectsInput, IReadOnlyList<ProjectDto>>(input);
