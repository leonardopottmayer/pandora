using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBacklog;

/// <param name="ShowCompleted">Include items in a completed-category state; removed ones never show.</param>
/// <param name="IterationId">Only the items of this iteration.</param>
/// <param name="WithoutIteration">Only the items in no iteration; wins over <paramref name="IterationId"/>.</param>
public sealed record GetBacklogInput(
    Guid UserId, string Key, Guid LevelId, bool ShowCompleted, Guid? IterationId, bool WithoutIteration);

/// <summary>A backlog level's items (of the level's types) by rank, as a flat list.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetBacklogQuery(GetBacklogInput input) : QueryBase<GetBacklogInput, BacklogDto>(input);
