using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Integrations.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Integrations.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Integrations.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddIntegrationsPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(IntegrationsController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddIntegrationsMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<IntegrationTools>(TarsMcpJson.SerializerOptions);
}
