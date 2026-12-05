using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Queries.GetGoals;

public sealed record GetGoalsInput(Guid UserId, bool Archived);

/// <summary>The user's goals, active or archived, each with its target periods.</summary>
[RequiresPermission(GoalsPermissions.Goals.Read)]
public sealed class GetGoalsQuery(GetGoalsInput input) : QueryBase<GetGoalsInput, IReadOnlyList<GoalDto>>(input);
