using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Goals.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Goals.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Goals.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddGoalsPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(GoalsController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddGoalsMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<GoalTools>(TarsMcpJson.SerializerOptions).WithTools<GoalEntryTools>(TarsMcpJson.SerializerOptions);
}
