using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAreas;

public sealed record GetAreasInput(Guid UserId, string Key);

/// <summary>A project's area tree, siblings by position.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetAreasQuery(GetAreasInput input) : QueryBase<GetAreasInput, IReadOnlyList<AreaDto>>(input);
