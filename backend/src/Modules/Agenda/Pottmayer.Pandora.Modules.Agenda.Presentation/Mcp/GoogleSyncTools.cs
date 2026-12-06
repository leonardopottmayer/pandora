using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Agenda.Abstractions;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.BindGoogleCalendars;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.BindGoogleTaskLists;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.SyncCalendarBinding;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.SyncTaskListBinding;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.UnlinkCalendar;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.UnlinkTaskList;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetCalendarBindings;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetGoogleCalendars;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetGoogleTaskLists;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetSyncConflicts;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetTaskListBindings;
using Pottmayer.Pandora.Modules.Agenda.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Agenda.Presentation.Mcp;

/// <summary>The Agenda's Google Calendar and Google Tasks links, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class GoogleSyncTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "agenda_list_google_calendars", ReadOnly = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("The calendars a connected Google account can see, marking those already linked.")]
    [RequiresPermission(AgendaPermissions.Calendars.Read)]
    public async Task<IReadOnlyList<GoogleCalendarDto>> ListGoogleCalendarsAsync(
        [Description("The connected Google account id (Integrations).")] Guid accountId, CancellationToken ct = default) =>
        (await sender.Send(new GetGoogleCalendarsQuery(new GetGoogleCalendarsInput(UserId, accountId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_list_calendar_links", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's Google calendar links, with their sync status.")]
    [RequiresPermission(AgendaPermissions.Calendars.Read)]
    public async Task<IReadOnlyList<CalendarBindingDto>> ListCalendarLinksAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetCalendarBindingsQuery(new GetCalendarBindingsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_list_sync_conflicts", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Events both Pandora and Google changed between two syncs, newest first, with the version that lost.")]
    [RequiresPermission(AgendaPermissions.Calendars.Read)]
    public async Task<IReadOnlyList<SyncConflictDto>> ListSyncConflictsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetSyncConflictsQuery(new GetSyncConflictsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_link_google_calendars", OpenWorld = true, UseStructuredContent = true)]
    [Description("Brings Google calendars into Pandora, each as its own calendar; their events arrive on the first sync.")]
    [RequiresPermission(AgendaPermissions.Calendars.Create)]
    public async Task<IReadOnlyList<CalendarBindingDto>> LinkCalendarsAsync(
        [Description("The connected Google account id (Integrations).")] Guid accountId,
        [Description("Google calendar ids, from agenda_list_google_calendars.")] IReadOnlyList<string> calendarIds,
        CancellationToken ct = default) =>
        (await sender.Send(new BindGoogleCalendarsCommand(new BindGoogleCalendarsInput(UserId, accountId, calendarIds)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_sync_calendar_link", Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Syncs a Google calendar link now, resuming it if it had stopped.")]
    [RequiresPermission(AgendaPermissions.Calendars.Update)]
    public async Task<CalendarBindingDto> SyncCalendarLinkAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SyncCalendarBindingNowCommand(new SyncCalendarBindingNowInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_unlink_calendar", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Stops syncing a Google calendar; the calendar and its events stay as a local calendar.")]
    [RequiresPermission(AgendaPermissions.Calendars.Delete)]
    public async Task<bool> UnlinkCalendarAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new UnlinkCalendarCommand(new UnlinkCalendarInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_list_google_task_lists", ReadOnly = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("The task lists of a connected Google account, marking those already linked.")]
    [RequiresPermission(AgendaPermissions.Lists.Read)]
    public async Task<IReadOnlyList<GoogleTaskListDto>> ListGoogleTaskListsAsync(
        [Description("The connected Google account id (Integrations).")] Guid accountId, CancellationToken ct = default) =>
        (await sender.Send(new GetGoogleTaskListsQuery(new GetGoogleTaskListsInput(UserId, accountId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_list_task_list_links", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's Google task list links, with their sync status.")]
    [RequiresPermission(AgendaPermissions.Lists.Read)]
    public async Task<IReadOnlyList<TaskListBindingDto>> ListTaskListLinksAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTaskListBindingsQuery(new GetTaskListBindingsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_link_google_task_lists", OpenWorld = true, UseStructuredContent = true)]
    [Description("Syncs Google task lists with Pandora, each as its own list; their tasks arrive on the first sync.")]
    [RequiresPermission(AgendaPermissions.Lists.Create)]
    public async Task<IReadOnlyList<TaskListBindingDto>> LinkTaskListsAsync(
        [Description("The connected Google account id (Integrations).")] Guid accountId,
        [Description("Google task list ids, from agenda_list_google_task_lists.")] IReadOnlyList<string> listIds,
        CancellationToken ct = default) =>
        (await sender.Send(new BindGoogleTaskListsCommand(new BindGoogleTaskListsInput(UserId, accountId, listIds)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_sync_task_list_link", Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Syncs a Google task list link now, resuming it if it had stopped.")]
    [RequiresPermission(AgendaPermissions.Lists.Update)]
    public async Task<TaskListBindingDto> SyncTaskListLinkAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SyncTaskListBindingNowCommand(new SyncTaskListBindingNowInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_unlink_task_list", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Stops syncing a Google task list; the list and its tasks stay.")]
    [RequiresPermission(AgendaPermissions.Lists.Delete)]
    public async Task<bool> UnlinkTaskListAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new UnlinkTaskListCommand(new UnlinkTaskListInput(UserId, id)), ct)).Unwrap();
}
