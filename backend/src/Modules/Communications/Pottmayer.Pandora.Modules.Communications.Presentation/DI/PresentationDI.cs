using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Communications.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Communications.Presentation.DI;

public static class PresentationDI
{
    /// <summary>Registers the Communications module's controllers as an MVC application part.</summary>
    public static IMvcBuilder AddCommunicationsPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(PresentationDI).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddCommunicationsMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<MailboxTools>(TarsMcpJson.SerializerOptions).WithTools<MessageTools>(TarsMcpJson.SerializerOptions).WithTools<LabelTools>(TarsMcpJson.SerializerOptions).WithTools<RuleTools>(TarsMcpJson.SerializerOptions);
}
