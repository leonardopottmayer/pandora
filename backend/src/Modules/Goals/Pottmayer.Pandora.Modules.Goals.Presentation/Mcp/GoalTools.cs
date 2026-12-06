using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.CreateGoal;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.DeleteGoal;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.SetGoalArchived;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.UpdateGoal;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Application.Queries.GetGoals;
using Pottmayer.Pandora.Modules.Goals.Application.Queries.GetSources;
using Pottmayer.Pandora.Modules.Goals.Application.Queries.GetToday;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Goals.Presentation.Mcp;

/// <summary>The user's goals, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class GoalTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Values =
        "kind: quantity (a sum), duration (minutes), check (done or not), value (a measurement), scale (1 to 5). "
        + "rule: at-least, at-most, between (target to targetMax), reach (a deadline goal's end value). "
        + "period: day, week, month, quarter or year for a recurring goal; null for a deadline goal. "
        + "display: ring, bar, number or streak.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "goals_list_goals", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's goals with their targets over time. Archived goals only when archived is true.")]
    [RequiresPermission(GoalsPermissions.Goals.Read)]
    public async Task<IReadOnlyList<GoalDto>> ListAsync(bool archived = false, CancellationToken ct = default) =>
        (await sender.Send(new GetGoalsQuery(new GetGoalsInput(UserId, archived)), ct)).Unwrap();

    [McpServerTool(Name = "goals_get_today", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Where each active goal that counts today stands in its current period: the value so far and the target.")]
    [RequiresPermission(GoalsPermissions.Goals.Read)]
    public async Task<IReadOnlyList<GoalTodayDto>> TodayAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTodayQuery(new GetTodayInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "goals_list_sources", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("What a goal can follow in Finances instead of manual entries: budgets, savings contributions and balances, with their ids for goals_create_goal.")]
    [RequiresPermission(GoalsPermissions.Goals.Read)]
    public async Task<GoalSourceOptions> ListSourcesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetSourcesQuery(new GetSourcesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "goals_create_goal", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a goal starting today. " + Values)]
    [RequiresPermission(GoalsPermissions.Goals.Create)]
    public async Task<GoalDto> CreateAsync(
        string name, string kind,
        [Description("recurring (per period) or deadline (reach a value by a date).")] string shape,
        string rule, string? period, decimal target, decimal? targetMax = null,
        [Description("The deadline goal's end date.")] DateOnly? deadline = null,
        [Description("The unit of a quantity or value goal (km, pages, kg).")] string? unit = null,
        [Description("Days a daily goal counts: bit 0 = Monday … bit 6 = Sunday; 127 is every day.")] short weekdays = 127,
        [Description("Show whether the user is ahead or behind the pace of the period.")] bool pace = false,
        string display = "ring", string? color = null, string? icon = null,
        [Description("manual, or a Finances source: budget, contributions, balance (see goals_list_sources).")] string source = "manual",
        [Description("The id of the budget, savings class or account the source follows.")] Guid? sourceRef = null,
        string? currency = null,
        [Description("Times of day (HH:mm) to remind the user to log a manual goal.")] IReadOnlyList<TimeOnly>? reminderTimes = null,
        [Description("Shortcut values offered when logging a quantity or duration goal.")] IReadOnlyList<decimal>? quickValues = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateGoalCommand(new CreateGoalInput(
            UserId, name, kind, shape, rule, period, unit, color, icon, weekdays, pace, display, deadline,
            target, targetMax, source, sourceRef, currency, reminderTimes, quickValues)), ct)).Unwrap();

    [McpServerTool(Name = "goals_update_goal", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces what a goal allows changing after creation; send every field, read the current ones with goals_list_goals. " + Values)]
    [RequiresPermission(GoalsPermissions.Goals.Update)]
    public async Task<GoalDto> UpdateAsync(
        Guid id, string name, decimal target,
        [Description("The first day of the goal's current period: a changed target holds from it on, past periods keep theirs.")] DateOnly targetFrom,
        decimal? targetMax = null, DateOnly? deadline = null, string? unit = null, short weekdays = 127, bool pace = false,
        string display = "ring", string? color = null, string? icon = null,
        IReadOnlyList<TimeOnly>? reminderTimes = null, IReadOnlyList<decimal>? quickValues = null,
        CancellationToken ct = default) =>
        (await sender.Send(new UpdateGoalCommand(new UpdateGoalInput(
            UserId, id, name, unit, color, icon, weekdays, pace, display, deadline, target, targetMax, targetFrom,
            reminderTimes, quickValues)), ct)).Unwrap();

    [McpServerTool(Name = "goals_archive_goal", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives a goal: it stops counting and leaves the list, keeping its history.")]
    [RequiresPermission(GoalsPermissions.Goals.Update)]
    public async Task<GoalDto> ArchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetGoalArchivedCommand(new SetGoalArchivedInput(UserId, id, true)), ct)).Unwrap();

    [McpServerTool(Name = "goals_unarchive_goal", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Brings an archived goal back to the list.")]
    [RequiresPermission(GoalsPermissions.Goals.Update)]
    public async Task<GoalDto> UnarchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetGoalArchivedCommand(new SetGoalArchivedInput(UserId, id, false)), ct)).Unwrap();

    [McpServerTool(Name = "goals_delete_goal", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a goal and all its entries for good. Prefer goals_archive_goal to keep the history.")]
    [RequiresPermission(GoalsPermissions.Goals.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteGoalCommand(new DeleteGoalInput(UserId, id)), ct)).Unwrap();
}
