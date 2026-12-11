using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetCumulativeFlow;

public sealed record GetCumulativeFlowInput(Guid UserId, string Key, DateOnly? From, DateOnly? To, Guid? LevelId, Guid? SavedQueryId);

/// <summary>Items per state category per day (30 days by default), of a level or of the items a saved query matches.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetCumulativeFlowQuery(GetCumulativeFlowInput input) : QueryBase<GetCumulativeFlowInput, FlowDto>(input);
