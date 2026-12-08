using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Whiteboards.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Whiteboards.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddWhiteboardsPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(WhiteboardsController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddWhiteboardsMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<BoardTools>(TarsMcpJson.SerializerOptions).WithTools<BoardItemTools>(TarsMcpJson.SerializerOptions);
}
