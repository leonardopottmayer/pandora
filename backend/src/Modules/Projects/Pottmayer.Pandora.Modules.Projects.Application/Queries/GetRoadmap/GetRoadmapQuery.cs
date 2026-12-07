using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetRoadmap;

/// <param name="From">With <paramref name="To"/>, keeps the bars that overlap the range; items without dates always come.</param>
public sealed record GetRoadmapInput(Guid UserId, string Key, Guid? LevelId, DateOnly? From, DateOnly? To);

/// <summary>The roadmap: a level's items (not removed) with their dates, the predecessor links between them, and the releases not archived.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetRoadmapQuery(GetRoadmapInput input) : QueryBase<GetRoadmapInput, RoadmapDto>(input);
