using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Files.Presentation.Mcp;
using Pottmayer.Tars.Ai.Mcp;

namespace Pottmayer.Pandora.Modules.Files.Presentation.DI;

public static class PresentationDI
{
    /// <summary>Registers the Files module's controllers as an MVC application part.</summary>
    public static IMvcBuilder AddFilesPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(PresentationDI).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md): the library only; the catalog is set up on the desktop.</summary>
    public static IMcpServerBuilder AddFilesMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<LibraryTools>(TarsMcpJson.SerializerOptions);
}
