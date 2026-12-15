using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Application.Assistant;
using Pottmayer.Tars.Core.Mediator.DI;
using Pottmayer.Tars.FeatureFlags.DI;
using Pottmayer.Tars.Security.Authorization.DI;

namespace Pottmayer.Pandora.Modules.Projects.Application.DI;

public static class ApplicationDI
{
    public static IServiceCollection AddProjectsApplication(this IServiceCollection services)
    {
        services.AddTarsMediator(opts =>
            opts.RegisterHandlersFromAssembly(typeof(ApplicationDI).Assembly));

        // What an administrator can switch off and grant in this module (see the Admin module).
        services.AddTarsFeatureFlagDefinitions(f => f.Add(ProjectsFeatures.Projects));
        services.AddTarsPermissionDefinitions(p => p
            .CheckUsagesIn(typeof(ApplicationDI).Assembly)
            .Module(ProjectsPermissions.Module, feature: ProjectsFeatures.Projects)
                .Resource(ProjectsPermissions.Projects.Resource).Crud()
                .Resource(ProjectsPermissions.Items.Resource).Crud());

        // Work items by voice or text through the Assistant (J7).
        services.AddScoped<ILibraryUsageSource, ProjectsLibraryUsageSource>();
        services.AddScoped<IAssistantTool, CreateWorkItemTool>();
        services.AddScoped<IAssistantTool, ListWorkItemsTool>();
        services.AddScoped<IAssistantTool, UpdateWorkItemTool>();
        services.AddScoped<IAssistantTool, CommentWorkItemTool>();

        return services;
    }
}
