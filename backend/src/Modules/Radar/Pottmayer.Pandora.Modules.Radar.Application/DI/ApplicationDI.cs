using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Fetching;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Tars.Core.Mediator.DI;
using Pottmayer.Tars.FeatureFlags.DI;
using Pottmayer.Tars.Messaging.DI;
using Pottmayer.Tars.Security.Authorization.DI;

namespace Pottmayer.Pandora.Modules.Radar.Application.DI;

public static class ApplicationDI
{
    public static IServiceCollection AddRadarApplication(this IServiceCollection services)
    {
        services.AddScoped<RadarPlugins>();
        services.AddScoped<SourceResolver>();
        services.AddScoped<SourceFetcher>();
        services.AddScoped<Scoring.ItemScorer>();
        services.AddScoped<RadarFlags>();

        services.AddTarsMediator(opts =>
            opts.RegisterHandlersFromAssembly(typeof(ApplicationDI).Assembly));
        // 👍/👎 taps on Radar notifications (Channels' InboundInteractionReceived).
        services.AddIntegrationEventHandlersFromAssembly(typeof(ApplicationDI).Assembly);

        // What an administrator can switch off and grant in this module (see the Admin module).
        services.AddTarsFeatureFlagDefinitions(f => f
            .Add(RadarFeatures.Radar)
            .Add(RadarFeatures.Ai, parent: RadarFeatures.Radar)
            .Add(RadarFeatures.Digest, parent: RadarFeatures.Radar));
        services.AddTarsPermissionDefinitions(p => p
            .CheckUsagesIn(typeof(ApplicationDI).Assembly)
            .Module(RadarPermissions.Module, feature: RadarFeatures.Radar)
                .Resource(RadarPermissions.Radars.Resource).Crud()
                .Resource(RadarPermissions.Sources.Resource).Crud()
                .Resource(RadarPermissions.Items.Resource).Read().Update());

        return services;
    }
}
