using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CloseSprint;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateIteration;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteIteration;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveIteration;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.RankItem;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.SetCapacity;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.StartSprint;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateIteration;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBacklog;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetIterations;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetSprint;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>
/// Planning as MCP tools: backlogs ordered by rank, the iteration tree (an iteration with dates is a sprint),
/// starting and closing sprints, and the members' capacity. Only the project's admins change iterations; members rank
/// items.
/// </summary>
[McpServerToolType]
public sealed class PlanningTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string KeyHint = "The project key, such as PAN.";

    private const string IterationHint = "The iteration id, from projects_list_iterations.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_get_backlog", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a backlog level's items in rank order (the order to work on them). Completed items are hidden unless asked; removed ones never show. Level ids come from projects_get_project.")]
    [RequiresPermission(ProjectsPermissions.Projects.Read)]
    public async Task<BacklogDto> GetBacklogAsync(
        [Description(KeyHint)] string key, Guid levelId, bool showCompleted = false,
        [Description("Only the items of this iteration.")] Guid? iterationId = null,
        [Description("Only the items in no iteration.")] bool withoutIteration = false, CancellationToken ct = default) =>
        (await sender.Send(new GetBacklogQuery(new GetBacklogInput(UserId, key, levelId, showCompleted, iterationId, withoutIteration)), ct)).Unwrap();

    [McpServerTool(Name = "projects_rank_item", OpenWorld = false, UseStructuredContent = true)]
    [Description("Reorders an item in the backlogs: puts it right after afterKey and/or right before beforeKey (items of the same project). Not a field change: no version, no history.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<RankDto> RankItemAsync(
        [Description("The item's key, such as PAN-12.")] string itemKey,
        [Description("The item to go right after.")] string? afterKey = null,
        [Description("The item to go right before.")] string? beforeKey = null, CancellationToken ct = default) =>
        (await sender.Send(new RankItemCommand(new RankItemInput(UserId, itemKey, afterKey, beforeKey)), ct)).Unwrap();

    [McpServerTool(Name = "projects_list_iterations", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a project's iteration tree (such as 2026 › Q4 › Sprint 23) with each node's path, dates, state (planned, active, closed) and whether it is a sprint.")]
    [RequiresPermission(ProjectsPermissions.Projects.Read)]
    public async Task<IReadOnlyList<IterationDto>> ListIterationsAsync([Description(KeyHint)] string key, CancellationToken ct = default) =>
        (await sender.Send(new GetIterationsQuery(new GetIterationsInput(UserId, key)), ct)).Unwrap();

    [McpServerTool(Name = "projects_create_iteration", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds an iteration at the end of a node's children, or at the top. Give both dates to make it a sprint. Names are unique among siblings.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<IterationDto> CreateIterationAsync(
        [Description(KeyHint)] string key, string name, [Description("The parent iteration; omit for the top.")] Guid? parentId = null,
        DateOnly? startDate = null, DateOnly? endDate = null, [Description("At most 500 characters.")] string? goal = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateIterationCommand(new CreateIterationInput(UserId, key, parentId, name, startDate, endDate, goal)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_iteration", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes an iteration's name, dates, goal or team days off; only the arguments given change. A started sprint keeps its dates.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<IterationDto> UpdateIterationAsync(
        [Description(KeyHint)] string key, [Description(IterationHint)] Guid iterationId, string? name = null,
        DateOnly? startDate = null, DateOnly? endDate = null, [Description("An empty string clears it.")] string? goal = null,
        [Description("The team's days off; replaces the list.")] DateOnly[]? daysOff = null, CancellationToken ct = default)
    {
        var current = Find((await sender.Send(new GetIterationsQuery(new GetIterationsInput(UserId, key)), ct)).Unwrap(), iterationId);
        return (await sender.Send(new UpdateIterationCommand(new UpdateIterationInput(
            UserId, key, iterationId, name ?? current?.Name ?? string.Empty, startDate ?? current?.StartDate, endDate ?? current?.EndDate,
            goal ?? current?.Goal, daysOff ?? [.. current?.DaysOff ?? []])), ct)).Unwrap();
    }

    [McpServerTool(Name = "projects_move_iteration", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves an iteration with its subtree under another iteration (or to the top) at a 0-based position among its new siblings. Returns the whole tree.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<IReadOnlyList<IterationDto>> MoveIterationAsync(
        [Description(KeyHint)] string key, [Description(IterationHint)] Guid iterationId, int position,
        [Description("The new parent; omit to move to the top.")] Guid? parentId = null, CancellationToken ct = default) =>
        (await sender.Send(new MoveIterationCommand(new MoveIterationInput(UserId, key, iterationId, parentId, position)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_iteration", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an iteration with every iteration below it; their items go back to the backlog, with a history entry each.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<bool> DeleteIterationAsync([Description(KeyHint)] string key, [Description(IterationHint)] Guid iterationId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteIterationCommand(new DeleteIterationInput(UserId, key, iterationId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_start_sprint", OpenWorld = false, UseStructuredContent = true)]
    [Description("Starts a planned sprint (an iteration with dates).")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<IterationDto> StartSprintAsync([Description(KeyHint)] string key, [Description(IterationHint)] Guid iterationId, CancellationToken ct = default) =>
        (await sender.Send(new StartSprintCommand(new StartSprintInput(UserId, key, iterationId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_close_sprint", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Closes a sprint for good. Its unfinished items (not completed, not removed) move to moveTo, or to the backlog when it is left out; finished items stay. Returns how many moved.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<CloseSprintResultDto> CloseSprintAsync(
        [Description(KeyHint)] string key, [Description(IterationHint)] Guid iterationId,
        [Description("Another iteration that is not closed, usually the next sprint.")] Guid? moveTo = null, CancellationToken ct = default) =>
        (await sender.Send(new CloseSprintCommand(new CloseSprintInput(UserId, key, iterationId, moveTo)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_sprint", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a sprint planned against capacity: working days, each member's capacity hours, remaining work per assignee (null: unassigned), story points, and its items by rank.")]
    [RequiresPermission(ProjectsPermissions.Projects.Read)]
    public async Task<SprintDto> GetSprintAsync([Description(KeyHint)] string key, [Description(IterationHint)] Guid iterationId, CancellationToken ct = default) =>
        (await sender.Send(new GetSprintQuery(new GetSprintInput(UserId, key, iterationId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_set_capacity", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a sprint's capacity: one row per project member with hours per working day (0 to 24) and their own days off. Members left out have no capacity.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<SprintDto> SetCapacityAsync(
        [Description(KeyHint)] string key, [Description(IterationHint)] Guid iterationId,
        [Description("Rows of userId, hoursPerDay and daysOff.")] CapacityEntry[] capacity, CancellationToken ct = default) =>
        (await sender.Send(new SetCapacityCommand(new SetCapacityInput(UserId, key, iterationId, capacity)), ct)).Unwrap();

    private static IterationDto? Find(IEnumerable<IterationDto> nodes, Guid id) =>
        nodes.Select(n => n.Id == id ? n : Find(n.Children, id)).FirstOrDefault(n => n is not null);
}
