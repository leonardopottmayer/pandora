using Microsoft.Extensions.DependencyInjection;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddWhiteboardsPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(PresentationDI).Assembly);
        return builder;
    }
}
