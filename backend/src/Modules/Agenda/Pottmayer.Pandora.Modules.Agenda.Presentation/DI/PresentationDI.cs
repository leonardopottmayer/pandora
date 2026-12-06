using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Agenda.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Agenda.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Agenda.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddAgendaPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(RemindersController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddAgendaMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<AgendaTools>().WithTools<CalendarTools>().WithTools<EventTools>()
            .WithTools<ReminderTools>().WithTools<TaskListTools>().WithTools<TaskTools>()
            .WithTools<AlertTools>().WithTools<GoogleSyncTools>();
}
