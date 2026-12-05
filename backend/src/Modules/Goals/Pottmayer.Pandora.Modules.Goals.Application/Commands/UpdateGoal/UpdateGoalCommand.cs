using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.UpdateGoal;

/// <param name="TargetFrom">The first day of the goal's current period: a changed target holds from it on (GO-4).</param>
public sealed record UpdateGoalInput(
    Guid UserId, Guid GoalId, string Name, string? Unit, string? Color, string? Icon, short Weekdays, bool Pace, string Display,
    DateOnly? Deadline, decimal Target, decimal? TargetMax, DateOnly TargetFrom,
    IReadOnlyList<TimeOnly>? ReminderTimes = null, IReadOnlyList<decimal>? QuickValues = null);

/// <summary>Changes what a goal allows after creation (GO-2), keeping past targets as they were (GO-4).</summary>
[RequiresPermission(GoalsPermissions.Goals.Update)]
public sealed class UpdateGoalCommand(UpdateGoalInput input) : CommandBase<UpdateGoalInput, GoalDto>(input);
