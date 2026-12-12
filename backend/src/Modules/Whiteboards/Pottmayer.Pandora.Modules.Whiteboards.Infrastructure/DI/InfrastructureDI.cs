using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Infrastructure.Jobs;

namespace Pottmayer.Pandora.Modules.Whiteboards.Infrastructure.DI;

public static class InfrastructureDI
{
    public static IServiceCollection AddWhiteboardsInfrastructure(this IServiceCollection services) =>
        services.AddHostedService<SystemPackSyncService>();
}
