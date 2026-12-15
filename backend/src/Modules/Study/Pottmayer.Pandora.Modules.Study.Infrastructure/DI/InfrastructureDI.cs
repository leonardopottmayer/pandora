using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pottmayer.Pandora.Modules.Study.Infrastructure.Jobs;

namespace Pottmayer.Pandora.Modules.Study.Infrastructure.DI;

public static class InfrastructureDI
{
    public static IHostApplicationBuilder AddStudyInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.Services.AddHostedService<StudyReminderSweepBackgroundService>();
        return builder;
    }
}
