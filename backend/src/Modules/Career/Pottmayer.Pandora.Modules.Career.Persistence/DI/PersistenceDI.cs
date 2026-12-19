using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Shared.Persistence.Interceptors;
using Pottmayer.Tars.Data.DI;
using Pottmayer.Tars.Data.Relational.DI;

namespace Pottmayer.Pandora.Modules.Career.Persistence.DI;

public static class PersistenceDI
{
    public static IServiceCollection AddCareerPersistence(this IServiceCollection services)
    {
        services.AddTarsRelationalData<CareerDbContext>(CareerModule.DatabaseKey, (sp, descriptor) =>
            new DbContextOptionsBuilder<CareerDbContext>()
                .UseNpgsql(descriptor.ConnectionString)
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>())
                .Options);

        services.AddTarsDataRepositoriesFromAssemblies(typeof(PersistenceDI));
        return services;
    }
}
