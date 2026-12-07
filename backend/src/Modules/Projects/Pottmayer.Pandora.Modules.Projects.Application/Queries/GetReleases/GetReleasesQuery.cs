using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetReleases;

public sealed record GetReleasesInput(Guid UserId, string Key);

/// <summary>A project's releases by target date (none last), then name.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetReleasesQuery(GetReleasesInput input) : QueryBase<GetReleasesInput, IReadOnlyList<ReleaseDto>>(input);
