using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Shared.Persistence.DI;
using Pottmayer.Pandora.Shared.Persistence.Interceptors;
using Pottmayer.Tars.Data.DI;
using Pottmayer.Tars.Data.Relational.DI;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.DI;

public static class PersistenceDI
{
    public static IServiceCollection AddProjectsPersistence(this IServiceCollection services)
    {
        services.AddTarsRelationalData<ProjectsDbContext>(ProjectsModule.DatabaseKey, (sp, descriptor) =>
            new DbContextOptionsBuilder<ProjectsDbContext>()
                .UseNpgsql(descriptor.ConnectionString)
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>())
                .Options);

        services.AddTarsDataRepositoriesFromAssemblies(typeof(PersistenceDI));
        services.AddPandoraDatabaseFileStorage(ProjectsModule.DatabaseKey);
        return services;
    }
}
