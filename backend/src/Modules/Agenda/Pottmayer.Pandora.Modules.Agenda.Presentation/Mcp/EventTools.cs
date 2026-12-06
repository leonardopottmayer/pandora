using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Agenda.Abstractions;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.CreateEvent;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.DeleteEvent;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.UpdateEvent;
using Pottmayer.Pandora.Modules.Agenda.Application.Errors;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetEvent;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetEvents;
using Pottmayer.Pandora.Modules.Agenda.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Agenda.Presentation.Mcp;

/// <summary>The user's calendar events, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class EventTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "agenda_list_events", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the event occurrences overlapping [from, to], recurring series expanded. Use agenda_get_event for a series' recurrence rule.")]
    [RequiresPermission(AgendaPermissions.Events.Read)]
    public async Task<IReadOnlyList<EventOccurrenceDto>> ListAsync(
        DateTimeOffset from, DateTimeOffset to,
        [Description("Only these calendars; null for all.")] IReadOnlyList<Guid>? calendarIds = null,
        CancellationToken ct = default) =>
        (await sender.Send(new GetEventsQuery(new GetEventsInput(UserId, from, to, calendarIds?.ToList())), ct)).Unwrap();

    [McpServerTool(Name = "agenda_get_event", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The event row (the series), including its recurrence rule.")]
    [RequiresPermission(AgendaPermissions.Events.Read)]
    public async Task<EventDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetEventQuery(new GetEventInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_create_event", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates an event: a single occurrence, or a series when rrule is set.")]
    [RequiresPermission(AgendaPermissions.Events.Create)]
    public async Task<EventDto> CreateAsync(
        Guid calendarId, string title, DateTimeOffset startsAt, DateTimeOffset endsAt,
        string? description = null, string? location = null, string? url = null, bool isAllDay = false,
        [Description("IANA time zone; null uses the calendar's.")] string? timeZone = null,
        [Description("RFC 5545 recurrence rule (FREQ=WEEKLY;BYDAY=MO); null for a single event.")] string? rrule = null,
        string? status = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateEventCommand(new CreateEventInput(
            UserId, calendarId, title, description, location, url, startsAt, endsAt, isAllDay, timeZone, rrule, status)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_update_event", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Edits an event within a scope; null fields stay as they are.")]
    [RequiresPermission(AgendaPermissions.Events.Update)]
    public async Task<EventDto> UpdateAsync(
        Guid id,
        [Description("this (one occurrence), this-and-future, or all (the whole series, default).")] string? scope = null,
        [Description("The start of the occurrence that this and this-and-future apply to.")] DateTimeOffset? occurrenceStart = null,
        string? title = null, string? description = null, string? location = null, string? url = null,
        DateTimeOffset? startsAt = null, DateTimeOffset? endsAt = null, bool? isAllDay = null,
        [Description("Moves the event to another calendar.")] Guid? calendarId = null,
        CancellationToken ct = default) =>
        (await sender.Send(new UpdateEventCommand(new UpdateEventInput(
            UserId, id, ParseScope(scope), occurrenceStart, title, description, location, url,
            startsAt, endsAt, isAllDay, calendarId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_delete_event", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an event within a scope.")]
    [RequiresPermission(AgendaPermissions.Events.Delete)]
    public async Task<bool> DeleteAsync(
        Guid id,
        [Description("this (one occurrence), this-and-future, or all (the whole series, default).")] string? scope = null,
        [Description("The start of the occurrence that this and this-and-future apply to.")] DateTimeOffset? occurrenceStart = null,
        CancellationToken ct = default) =>
        (await sender.Send(new DeleteEventCommand(new DeleteEventInput(UserId, id, ParseScope(scope), occurrenceStart)), ct)).Unwrap();

    private static EventEditScope ParseScope(string? scope)
    {
        if (!EventEditScopeParser.TryParse(scope, out var parsed))
            Result<bool>.Failure([EventErrors.InvalidScope]).Unwrap();
        return parsed;
    }
}
