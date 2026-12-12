using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Shared.Persistence.DI;
using Pottmayer.Pandora.Shared.Persistence.Interceptors;
using Pottmayer.Tars.Data.DI;
using Pottmayer.Tars.Data.Relational.DI;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.DI;

public static class PersistenceDI
{
    public static IServiceCollection AddWhiteboardsPersistence(this IServiceCollection services)
    {
        services.AddTarsRelationalData<WhiteboardsDbContext>(WhiteboardsModule.DatabaseKey, (sp, descriptor) =>
            new DbContextOptionsBuilder<WhiteboardsDbContext>()
                .UseNpgsql(descriptor.ConnectionString)
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>())
                .Options);

        services.AddTarsDataRepositoriesFromAssemblies(typeof(PersistenceDI));
        services.AddPandoraDatabaseFileStorage(WhiteboardsModule.DatabaseKey);
        return services;
    }
}
