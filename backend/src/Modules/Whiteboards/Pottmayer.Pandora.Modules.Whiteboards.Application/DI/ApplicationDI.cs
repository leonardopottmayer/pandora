using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Tars.Core.Mediator.DI;
using Pottmayer.Tars.FeatureFlags.DI;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.Security.Authorization.DI;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.DI;

public static class ApplicationDI
{
    public static IServiceCollection AddWhiteboardsApplication(this IServiceCollection services)
    {
        services.AddScoped<BoardDocumentEditor>();

        services.AddTarsMediator(opts =>
            opts.RegisterHandlersFromAssembly(typeof(ApplicationDI).Assembly));

        // What an administrator can switch off and grant in this module (see the Admin module).
        services.AddTarsFeatureFlagDefinitions(f => f.Add(WhiteboardsFeatures.Whiteboards));
        services.AddTarsPermissionDefinitions(p => p
            .CheckUsagesIn(typeof(ApplicationDI).Assembly)
            .Module(WhiteboardsPermissions.Module, feature: WhiteboardsFeatures.Whiteboards)
                .Resource(WhiteboardsPermissions.Boards.Resource).Crud()
                .Resource(WhiteboardsPermissions.Templates.Resource).Read().Actions(PermissionActions.Create));

        return services;
    }
}
