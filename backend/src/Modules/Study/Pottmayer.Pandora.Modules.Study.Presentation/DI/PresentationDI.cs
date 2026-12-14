using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Study.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Study.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Study.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddStudyPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(StudyController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddStudyMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<StudyTopicTools>(TarsMcpJson.SerializerOptions)
               .WithTools<StudyCardTools>(TarsMcpJson.SerializerOptions)
               .WithTools<StudyReviewTools>(TarsMcpJson.SerializerOptions);
}
