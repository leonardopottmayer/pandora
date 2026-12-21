using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Shared.Persistence.Interceptors;
using Pottmayer.Tars.Data.DI;
using Pottmayer.Tars.Data.Relational.DI;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.DI;

public static class PersistenceDI
{
    public static IServiceCollection AddRadarPersistence(this IServiceCollection services)
    {
        services.AddTarsRelationalData<RadarDbContext>(RadarModule.DatabaseKey, (sp, descriptor) =>
            new DbContextOptionsBuilder<RadarDbContext>()
                .UseNpgsql(descriptor.ConnectionString)
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>())
                .Options);

        services.AddTarsDataRepositoriesFromAssemblies(typeof(PersistenceDI));
        return services;
    }
}
