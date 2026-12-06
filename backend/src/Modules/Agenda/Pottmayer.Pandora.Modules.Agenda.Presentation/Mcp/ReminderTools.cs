using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Agenda.Abstractions;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.AcknowledgeReminder;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.CancelReminder;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.CreateReminder;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.RenameReminder;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.SnoozeReminder;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetReminders;
using Pottmayer.Pandora.Modules.Agenda.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Agenda.Presentation.Mcp;

/// <summary>The user's reminders, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class ReminderTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "agenda_list_reminders", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's reminders, newest remind time first.")]
    [RequiresPermission(AgendaPermissions.Reminders.Read)]
    public async Task<IReadOnlyList<ReminderDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetRemindersQuery(new GetRemindersInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_create_reminder", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a reminder that fires at the given instant.")]
    [RequiresPermission(AgendaPermissions.Reminders.Create)]
    public async Task<ReminderDto> CreateAsync(
        string title, DateTimeOffset remindAt, string? notes = null,
        [Description("IANA time zone; null uses the user's.")] string? timeZone = null,
        [Description("RFC 5545 recurrence rule; null for a one-off reminder.")] string? rrule = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateReminderCommand(new CreateReminderInput(UserId, title, notes, remindAt, timeZone, rrule)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_rename_reminder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a reminder; its time, recurrence and status stay.")]
    [RequiresPermission(AgendaPermissions.Reminders.Update)]
    public async Task<bool> RenameAsync(Guid id, string title, CancellationToken ct = default) =>
        (await sender.Send(new RenameReminderCommand(new RenameReminderInput(UserId, id, title)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_acknowledge_reminder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Marks a reminder as seen.")]
    [RequiresPermission(AgendaPermissions.Reminders.Update)]
    public async Task<bool> AcknowledgeAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new AcknowledgeReminderCommand(new AcknowledgeReminderInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_snooze_reminder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Snoozes a reminder until the given instant.")]
    [RequiresPermission(AgendaPermissions.Reminders.Update)]
    public async Task<bool> SnoozeAsync(Guid id, DateTimeOffset until, CancellationToken ct = default) =>
        (await sender.Send(new SnoozeReminderCommand(new SnoozeReminderInput(UserId, id, until)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_cancel_reminder", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Cancels a reminder before it is acted on.")]
    [RequiresPermission(AgendaPermissions.Reminders.Delete)]
    public async Task<bool> CancelAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new CancelReminderCommand(new CancelReminderInput(UserId, id)), ct)).Unwrap();
}
