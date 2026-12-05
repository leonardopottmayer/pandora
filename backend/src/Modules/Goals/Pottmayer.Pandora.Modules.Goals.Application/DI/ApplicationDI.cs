using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Assistant;
using Pottmayer.Pandora.Modules.Goals.Application.Services;
using Pottmayer.Tars.Core.Mediator.DI;
using Pottmayer.Tars.Messaging.DI;
using Pottmayer.Tars.FeatureFlags.DI;
using Pottmayer.Tars.Security.Authorization.DI;

namespace Pottmayer.Pandora.Modules.Goals.Application.DI;

public static class ApplicationDI
{
    public static IServiceCollection AddGoalsApplication(this IServiceCollection services)
    {
        services.AddScoped<GoalSourceFigures>();

        // The Goals contribution to the assistant tool catalog (G3).
        services.AddScoped<IAssistantTool, LogGoalEntryTool>();
        services.AddScoped<IAssistantTool, GoalsTodayTool>();

        services.AddTarsMediator(opts =>
            opts.RegisterHandlersFromAssembly(typeof(ApplicationDI).Assembly));

        // Integration-event subscribers: the reminder buttons (GO-19).
        services.AddIntegrationEventHandlersFromAssembly(typeof(ApplicationDI).Assembly);

        // What an administrator can switch off and grant in this module (see the Admin module).
        services.AddTarsFeatureFlagDefinitions(f => f.Add(GoalsFeatures.Goals));
        services.AddTarsPermissionDefinitions(p => p
            .CheckUsagesIn(typeof(ApplicationDI).Assembly)
            .Module(GoalsPermissions.Module, feature: GoalsFeatures.Goals)
                .Resource(GoalsPermissions.Goals.Resource).Crud()
                .Resource(GoalsPermissions.Entries.Resource).Read().Create().Delete());

        return services;
    }
}
