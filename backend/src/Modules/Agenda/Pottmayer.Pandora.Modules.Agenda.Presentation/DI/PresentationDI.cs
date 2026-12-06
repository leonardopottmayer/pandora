using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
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
        builder.WithTools<AgendaTools>(TarsMcpJson.SerializerOptions).WithTools<CalendarTools>(TarsMcpJson.SerializerOptions).WithTools<EventTools>(TarsMcpJson.SerializerOptions)
            .WithTools<ReminderTools>(TarsMcpJson.SerializerOptions).WithTools<TaskListTools>(TarsMcpJson.SerializerOptions).WithTools<TaskTools>(TarsMcpJson.SerializerOptions)
            .WithTools<AlertTools>(TarsMcpJson.SerializerOptions).WithTools<GoogleSyncTools>(TarsMcpJson.SerializerOptions);
}
