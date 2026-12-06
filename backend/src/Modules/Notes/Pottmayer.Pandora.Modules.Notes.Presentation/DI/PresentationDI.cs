using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Notes.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Notes.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Notes.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddNotesPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(PagesController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddNotesMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<SpaceTools>(TarsMcpJson.SerializerOptions).WithTools<FolderTools>(TarsMcpJson.SerializerOptions).WithTools<PageTools>(TarsMcpJson.SerializerOptions)
            .WithTools<PageHistoryTools>(TarsMcpJson.SerializerOptions).WithTools<NotesSettingsTools>(TarsMcpJson.SerializerOptions).WithTools<MediaTools>(TarsMcpJson.SerializerOptions);
}
