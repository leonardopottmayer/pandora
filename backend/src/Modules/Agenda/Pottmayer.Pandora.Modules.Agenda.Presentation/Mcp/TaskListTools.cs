using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Agenda.Abstractions;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.CreateTaskList;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.DeleteTaskList;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.UpdateTaskList;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetTaskLists;
using Pottmayer.Pandora.Modules.Agenda.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Agenda.Presentation.Mcp;

/// <summary>The user's task lists, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class TaskListTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "agenda_list_task_lists", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's task lists, with the ids the task tools take.")]
    [RequiresPermission(AgendaPermissions.Lists.Read)]
    public async Task<IReadOnlyList<TaskListDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTaskListsQuery(new GetTaskListsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_create_task_list", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a task list.")]
    [RequiresPermission(AgendaPermissions.Lists.Create)]
    public async Task<TaskListDto> CreateAsync(string name, bool isDefault = false, int position = 0, CancellationToken ct = default) =>
        (await sender.Send(new CreateTaskListCommand(new CreateTaskListInput(UserId, name, isDefault, position)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_update_task_list", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames, reorders, sets as default or archives a task list; null fields stay as they are.")]
    [RequiresPermission(AgendaPermissions.Lists.Update)]
    public async Task<TaskListDto> UpdateAsync(
        Guid id, string? name = null, int? position = null, bool? isDefault = null, bool archive = false,
        CancellationToken ct = default) =>
        (await sender.Send(new UpdateTaskListCommand(new UpdateTaskListInput(UserId, id, name, position, isDefault, archive)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_delete_task_list", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an empty task list.")]
    [RequiresPermission(AgendaPermissions.Lists.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteTaskListCommand(new DeleteTaskListInput(UserId, id)), ct)).Unwrap();
}
