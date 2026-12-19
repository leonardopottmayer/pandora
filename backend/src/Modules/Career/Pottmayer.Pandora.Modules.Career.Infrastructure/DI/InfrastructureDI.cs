using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pottmayer.Pandora.Modules.Career.Infrastructure.Jobs;

namespace Pottmayer.Pandora.Modules.Career.Infrastructure.DI;

public static class InfrastructureDI
{
    public static IHostApplicationBuilder AddCareerInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.Services.AddHostedService<CareerImportBackgroundService>();
        return builder;
    }
}
