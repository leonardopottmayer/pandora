using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Agenda.Abstractions;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.CreateCalendar;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.DeleteCalendar;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.UpdateCalendar;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetCalendars;
using Pottmayer.Pandora.Modules.Agenda.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Agenda.Presentation.Mcp;

/// <summary>The user's calendars, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class CalendarTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "agenda_list_calendars", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's calendars, with the ids the event tools take.")]
    [RequiresPermission(AgendaPermissions.Calendars.Read)]
    public async Task<IReadOnlyList<CalendarDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetCalendarsQuery(new GetCalendarsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_create_calendar", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a calendar.")]
    [RequiresPermission(AgendaPermissions.Calendars.Create)]
    public async Task<CalendarDto> CreateAsync(
        string name, string? color = null, bool isDefault = false,
        [Description("IANA time zone (America/Sao_Paulo); null uses the user's.")] string? timeZone = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateCalendarCommand(new CreateCalendarInput(UserId, name, color, isDefault, timeZone)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_update_calendar", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Edits a calendar; null fields stay as they are. archive=true hides it.")]
    [RequiresPermission(AgendaPermissions.Calendars.Update)]
    public async Task<CalendarDto> UpdateAsync(
        Guid id, string? name = null, string? color = null, bool? isVisible = null, string? timeZone = null,
        bool? isDefault = null, bool archive = false, CancellationToken ct = default) =>
        (await sender.Send(new UpdateCalendarCommand(new UpdateCalendarInput(UserId, id, name, color, isVisible, timeZone, isDefault, archive)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_delete_calendar", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an empty calendar. Refused while it still has events; archive it with agenda_update_calendar instead.")]
    [RequiresPermission(AgendaPermissions.Calendars.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteCalendarCommand(new DeleteCalendarInput(UserId, id)), ct)).Unwrap();
}
