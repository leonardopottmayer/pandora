using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Career.Application.Assistant;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Tars.Core.Mediator.DI;
using Pottmayer.Tars.FeatureFlags.DI;
using Pottmayer.Tars.Security.Authorization.DI;

namespace Pottmayer.Pandora.Modules.Career.Application.DI;

public static class ApplicationDI
{
    public static IServiceCollection AddCareerApplication(this IServiceCollection services)
    {
        services.AddScoped<NotesPages>();
        services.AddScoped<IAssistantTool, NoteCareerLogTool>();

        services.AddTarsMediator(opts =>
            opts.RegisterHandlersFromAssembly(typeof(ApplicationDI).Assembly));

        // What an administrator can switch off and grant in this module (see the Admin module).
        services.AddTarsFeatureFlagDefinitions(f => f.Add(CareerFeatures.Career));
        services.AddTarsPermissionDefinitions(p => p
            .CheckUsagesIn(typeof(ApplicationDI).Assembly)
            .Module(CareerPermissions.Module, feature: CareerFeatures.Career)
                .Resource(CareerPermissions.Profile.Resource).Read().Update()
                .Resource(CareerPermissions.Companies.Resource).Crud()
                .Resource(CareerPermissions.Positions.Resource).Crud()
                .Resource(CareerPermissions.Salaries.Resource).Crud()
                .Resource(CareerPermissions.Projects.Resource).Crud()
                .Resource(CareerPermissions.Technologies.Resource).Crud()
                .Resource(CareerPermissions.Log.Resource).Crud()
                .Resource(CareerPermissions.Achievements.Resource).Crud()
                .Resource(CareerPermissions.Rules.Resource).Crud()
                .Resource(CareerPermissions.Documents.Resource).Crud()
                .Resource(CareerPermissions.Credentials.Resource).Crud()
                .Resource(CareerPermissions.Imports.Resource).Read().Create()
                .Resource(CareerPermissions.Inbox.Resource).Read().Update());

        return services;
    }
}
