using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Application.SystemPacks;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Tars.Core.Mediator.DI;
using Pottmayer.Tars.FeatureFlags.DI;
using Pottmayer.Tars.Security.Authorization.DI;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.DI;

public static class ApplicationDI
{
    public static IServiceCollection AddWhiteboardsApplication(this IServiceCollection services)
    {
        services.AddTarsMediator(opts =>
            opts.RegisterHandlersFromAssembly(typeof(ApplicationDI).Assembly));

        // What an administrator can switch off and grant in this module (see the Admin module).
        services.AddTarsFeatureFlagDefinitions(f => f.Add(WhiteboardsFeatures.Whiteboards));
        services.AddTarsPermissionDefinitions(p => p
            .CheckUsagesIn(typeof(ApplicationDI).Assembly)
            .Module(WhiteboardsPermissions.Module, feature: WhiteboardsFeatures.Whiteboards)
                .Resource(WhiteboardsPermissions.Boards.Resource).Crud()
                .Resource(WhiteboardsPermissions.Templates.Resource).Crud()
                .Resource(WhiteboardsPermissions.Packs.Resource).Read());

        services.AddSingleton(new BoardItemTypes(BoardItemTypes.BuiltIn));
        services.AddScoped<SystemPackSync>();
        services.AddScoped<BoardDocumentEditor>();
        services.AddScoped<ILibraryUsageSource, WhiteboardsLibraryUsageSource>();
        services.AddSingleton<DiagramImport>();

        return services;
    }
}
