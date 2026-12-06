using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Agenda.Abstractions;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.SavePreferences;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetPreferences;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetToday;
using Pottmayer.Pandora.Modules.Agenda.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Agenda.Presentation.Mcp;

/// <summary>The user's day view and Agenda preferences, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class AgendaTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "agenda_get_today", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The unified day view: today's events, tasks and reminders, ordered by time.")]
    [RequiresPermission(AgendaPermissions.Events.Read)]
    [RequiresPermission(AgendaPermissions.Reminders.Read)]
    [RequiresPermission(AgendaPermissions.Tasks.Read)]
    public async Task<IReadOnlyList<TodayItemDto>> TodayAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTodayQuery(new GetTodayInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_get_preferences", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's Agenda preferences; the defaults when never saved.")]
    [RequiresPermission(AgendaPermissions.Preferences.Read)]
    public async Task<AgendaPreferencesDto> GetPreferencesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetPreferencesQuery(new GetPreferencesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_update_preferences", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Saves the user's Agenda preferences.")]
    [RequiresPermission(AgendaPermissions.Preferences.Update)]
    public async Task<AgendaPreferencesDto> SavePreferencesAsync(
        [Description("Minutes before a due task or an event that a new alert fires by default.")] int defaultAlertOffsetMinutes,
        CancellationToken ct = default) =>
        (await sender.Send(new SavePreferencesCommand(new SavePreferencesInput(UserId, defaultAlertOffsetMinutes)), ct)).Unwrap();
}
