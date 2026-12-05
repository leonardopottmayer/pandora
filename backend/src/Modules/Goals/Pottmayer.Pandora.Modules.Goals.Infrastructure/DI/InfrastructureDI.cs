using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pottmayer.Pandora.Modules.Goals.Infrastructure.Jobs;

namespace Pottmayer.Pandora.Modules.Goals.Infrastructure.DI;

public static class InfrastructureDI
{
    public static IHostApplicationBuilder AddGoalsInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.Services.AddHostedService<GoalReminderSweepBackgroundService>();
        return builder;
    }
}
