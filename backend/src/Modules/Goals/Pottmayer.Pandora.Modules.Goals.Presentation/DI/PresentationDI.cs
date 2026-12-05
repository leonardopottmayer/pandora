using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Goals.Presentation.Controllers;

namespace Pottmayer.Pandora.Modules.Goals.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddGoalsPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(GoalsController).Assembly);
        return builder;
    }
}
