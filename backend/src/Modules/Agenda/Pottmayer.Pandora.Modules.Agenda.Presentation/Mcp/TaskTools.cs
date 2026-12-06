using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Agenda.Abstractions;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.CompleteTask;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.CreateTask;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.DeleteTask;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.ReopenTask;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.UpdateTask;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetTasks;
using Pottmayer.Pandora.Modules.Agenda.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Agenda.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Agenda.Presentation.Mcp;

/// <summary>The user's tasks, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class TaskTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "agenda_list_tasks", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's tasks, optionally filtered by list, status and due bucket.")]
    [RequiresPermission(AgendaPermissions.Tasks.Read)]
    public async Task<IReadOnlyList<TaskDto>> ListAsync(
        Guid? listId = null,
        [Description("todo, in-progress, done or cancelled.")] string? status = null,
        [Description("overdue, today, week, later or none (no due date).")] string? due = null,
        CancellationToken ct = default) =>
        (await sender.Send(new GetTasksQuery(new GetTasksInput(UserId, listId, Parse<TaskItemStatus>(status), Parse<TaskDueBucket>(due))), ct)).Unwrap();

    [McpServerTool(Name = "agenda_create_task", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a task in a list, or a subtask when parentTaskId is set.")]
    [RequiresPermission(AgendaPermissions.Tasks.Create)]
    public async Task<TaskDto> CreateAsync(
        Guid listId, string title, string? notes = null, Guid? parentTaskId = null,
        DateTimeOffset? dueAt = null,
        [Description("Whether dueAt carries a time of day; false means only the date counts.")] bool dueHasTime = false,
        [Description("none, low, medium or high.")] string? priority = null,
        [Description("IANA time zone; null uses the user's.")] string? timeZone = null,
        [Description("RFC 5545 recurrence rule; completing the task spawns the next one.")] string? rrule = null,
        int position = 0, CancellationToken ct = default) =>
        (await sender.Send(new CreateTaskCommand(new CreateTaskInput(
            UserId, listId, parentTaskId, title, notes, dueAt, dueHasTime, ParsePriority(priority), timeZone, rrule, position)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_update_task", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a task's title, notes, due date and priority; send every field, read the current ones with agenda_list_tasks.")]
    [RequiresPermission(AgendaPermissions.Tasks.Update)]
    public async Task<TaskDto> UpdateAsync(
        Guid id, string title, string? notes = null, DateTimeOffset? dueAt = null, bool dueHasTime = false,
        [Description("none, low, medium or high.")] string? priority = null,
        CancellationToken ct = default) =>
        (await sender.Send(new UpdateTaskCommand(new UpdateTaskInput(UserId, id, title, notes, dueAt, dueHasTime, ParsePriority(priority))), ct)).Unwrap();

    [McpServerTool(Name = "agenda_complete_task", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Completes a task; a recurring task also spawns its next instance.")]
    [RequiresPermission(AgendaPermissions.Tasks.Update)]
    public async Task<TaskDto> CompleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new CompleteTaskCommand(new CompleteTaskInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_reopen_task", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reopens a completed task.")]
    [RequiresPermission(AgendaPermissions.Tasks.Update)]
    public async Task<TaskDto> ReopenAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new ReopenTaskCommand(new ReopenTaskInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_delete_task", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a task.")]
    [RequiresPermission(AgendaPermissions.Tasks.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteTaskCommand(new DeleteTaskInput(UserId, id)), ct)).Unwrap();

    private static TaskPriority ParsePriority(string? priority) =>
        Enum.TryParse<TaskPriority>(priority, ignoreCase: true, out var p) ? p : TaskPriority.None;

    private static T? Parse<T>(string? value) where T : struct, Enum =>
        value is null ? null
        : Enum.TryParse<T>(value.Replace("-", ""), ignoreCase: true, out var parsed) ? parsed
        : throw new McpException($"Unknown value '{value}'.");
}
