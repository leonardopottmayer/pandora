using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Career.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Career.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Career.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddCareerPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(ProfileController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddCareerMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<CareerEmploymentTools>(TarsMcpJson.SerializerOptions)
               .WithTools<CareerWorkTools>(TarsMcpJson.SerializerOptions)
               .WithTools<CareerInboxTools>(TarsMcpJson.SerializerOptions)
               .WithTools<CareerAchievementTools>(TarsMcpJson.SerializerOptions)
               .WithTools<CareerDocumentTools>(TarsMcpJson.SerializerOptions);
}
