using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Tars.Data.Relational;

namespace Pottmayer.Pandora.Modules.Projects.Persistence;

internal sealed class ProjectsDbContext(DbContextOptions<ProjectsDbContext> options) : RelationalDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProjectsDbContext).Assembly);
    }
}
