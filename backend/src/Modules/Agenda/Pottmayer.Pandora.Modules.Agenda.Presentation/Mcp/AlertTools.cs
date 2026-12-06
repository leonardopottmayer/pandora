using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Agenda.Abstractions;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.CreateAlert;
using Pottmayer.Pandora.Modules.Agenda.Application.Commands.DeleteAlert;
using Pottmayer.Pandora.Modules.Agenda.Application.Queries.GetAlerts;
using Pottmayer.Pandora.Modules.Agenda.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Agenda.Presentation.Mcp;

/// <summary>Alerts on the user's tasks and events, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class AlertTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "agenda_list_alerts", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the alerts on a task or an event.")]
    [RequiresPermission(AgendaPermissions.Alerts.Read)]
    public async Task<IReadOnlyList<AlertDto>> ListAsync(
        [Description("task or event.")] string subjectType, Guid subjectId, CancellationToken ct = default) =>
        (await sender.Send(new GetAlertsQuery(new GetAlertsInput(UserId, subjectType, subjectId)), ct)).Unwrap();

    [McpServerTool(Name = "agenda_create_alert", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds an alert to a task (which must have a due date) or an event.")]
    [RequiresPermission(AgendaPermissions.Alerts.Create)]
    public async Task<AlertDto> CreateAsync(
        [Description("task or event.")] string subjectType, Guid subjectId,
        [Description("Minutes before the due time or the start that the alert fires.")] int offsetMinutes,
        [Description("Delivery channels; null uses the default.")] IReadOnlyList<string>? channels = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateAlertCommand(new CreateAlertInput(UserId, subjectType, subjectId, offsetMinutes, channels?.ToArray())), ct)).Unwrap();

    [McpServerTool(Name = "agenda_delete_alert", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes an alert.")]
    [RequiresPermission(AgendaPermissions.Alerts.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteAlertCommand(new DeleteAlertInput(UserId, id)), ct)).Unwrap();
}
