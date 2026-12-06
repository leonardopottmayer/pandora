using Microsoft.Extensions.DependencyInjection;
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
        builder.WithTools<SpaceTools>().WithTools<FolderTools>().WithTools<PageTools>()
            .WithTools<PageHistoryTools>().WithTools<NotesSettingsTools>().WithTools<MediaTools>();
}
