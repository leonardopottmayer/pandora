using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Channels.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Channels.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Channels.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddChannelsPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(ChannelsController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddChannelsMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<ChannelTools>(TarsMcpJson.SerializerOptions);
}
