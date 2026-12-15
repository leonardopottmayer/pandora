using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Shared.Persistence.Interceptors;
using Pottmayer.Tars.Data.DI;
using Pottmayer.Tars.Data.Relational.DI;

namespace Pottmayer.Pandora.Modules.Study.Persistence.DI;

public static class PersistenceDI
{
    public static IServiceCollection AddStudyPersistence(this IServiceCollection services)
    {
        services.AddTarsRelationalData<StudyDbContext>(StudyModule.DatabaseKey, (sp, descriptor) =>
            new DbContextOptionsBuilder<StudyDbContext>()
                .UseNpgsql(descriptor.ConnectionString)
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>())
                .Options);

        services.AddTarsDataRepositoriesFromAssemblies(typeof(PersistenceDI));
        return services;
    }
}
