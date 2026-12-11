using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetIterations;

public sealed record GetIterationsInput(Guid UserId, string Key);

/// <summary>A project's iteration tree, siblings by position.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetIterationsQuery(GetIterationsInput input) : QueryBase<GetIterationsInput, IReadOnlyList<IterationDto>>(input);
