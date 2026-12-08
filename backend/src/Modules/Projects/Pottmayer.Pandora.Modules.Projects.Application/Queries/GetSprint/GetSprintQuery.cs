using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetSprint;

public sealed record GetSprintInput(Guid UserId, string Key, Guid IterationId);

/// <summary>A sprint with its working days, capacity, planned work and items.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetSprintQuery(GetSprintInput input) : QueryBase<GetSprintInput, SprintDto>(input);
