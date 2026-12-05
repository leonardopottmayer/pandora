using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.CreateGoal;

/// <param name="Weekdays">Bit 0 = Monday … bit 6 = Sunday; daily goals only.</param>
/// <param name="TargetMax">The top of the range, for the rule <c>between</c> only.</param>
/// <param name="Source">Where the number comes from (G2); a budget goal ignores the target (GO-11).</param>
public sealed record CreateGoalInput(
    Guid UserId, string Name, string Kind, string Shape, string Rule, string? Period, string? Unit, string? Color, string? Icon,
    short Weekdays, bool Pace, string Display, DateOnly? Deadline, decimal Target, decimal? TargetMax,
    string Source = "manual", Guid? SourceRef = null, string? Currency = null,
    IReadOnlyList<TimeOnly>? ReminderTimes = null, IReadOnlyList<decimal>? QuickValues = null);

/// <summary>Creates a goal, starting on the user's today with its first target (GO-1, GO-4).</summary>
[RequiresPermission(GoalsPermissions.Goals.Create)]
public sealed class CreateGoalCommand(CreateGoalInput input) : CommandBase<CreateGoalInput, GoalDto>(input);
