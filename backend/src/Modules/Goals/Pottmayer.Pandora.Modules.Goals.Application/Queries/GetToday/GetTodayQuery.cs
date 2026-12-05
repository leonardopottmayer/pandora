using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Queries.GetToday;

public sealed record GetTodayInput(Guid UserId);

/// <summary>
/// Where each active goal that counts today stands in its current period (the whole goal for one with a deadline):
/// the value so far and the target in force. For the Assistant's <c>goals_today</c>.
/// </summary>
/// <param name="Target">Null when there is none to compare with (a budget month without a budget).</param>
public sealed record GoalTodayDto(
    Guid Id, string Name, string Kind, string Rule, string? Unit, string? Currency, decimal? Value, decimal? Target, decimal? TargetMax);

[RequiresPermission(GoalsPermissions.Goals.Read)]
public sealed class GetTodayQuery(GetTodayInput input) : QueryBase<GetTodayInput, IReadOnlyList<GoalTodayDto>>(input);
