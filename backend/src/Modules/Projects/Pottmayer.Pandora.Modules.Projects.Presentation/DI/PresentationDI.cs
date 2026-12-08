using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Projects.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddProjectsPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(ProjectsController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddProjectsMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<ProjectTools>(TarsMcpJson.SerializerOptions)
               .WithTools<ItemTools>(TarsMcpJson.SerializerOptions)
               .WithTools<ProcessTools>(TarsMcpJson.SerializerOptions)
               .WithTools<FieldTools>(TarsMcpJson.SerializerOptions)
               .WithTools<BoardTools>(TarsMcpJson.SerializerOptions)
               .WithTools<PlanningTools>(TarsMcpJson.SerializerOptions)
               .WithTools<QueryTools>(TarsMcpJson.SerializerOptions)
               .WithTools<LinkTools>(TarsMcpJson.SerializerOptions)
               .WithTools<AreaReleaseTools>(TarsMcpJson.SerializerOptions)
               .WithTools<ReportTools>(TarsMcpJson.SerializerOptions)
               .WithTools<DashboardTools>(TarsMcpJson.SerializerOptions);
}
