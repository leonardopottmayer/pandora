using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Radar.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Radar.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Radar.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddRadarPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(RadarsController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddRadarMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<RadarTools>(TarsMcpJson.SerializerOptions)
            .WithTools<RadarSourceTools>(TarsMcpJson.SerializerOptions)
            .WithTools<RadarItemTools>(TarsMcpJson.SerializerOptions)
            .WithTools<RadarTopicTools>(TarsMcpJson.SerializerOptions);
}
