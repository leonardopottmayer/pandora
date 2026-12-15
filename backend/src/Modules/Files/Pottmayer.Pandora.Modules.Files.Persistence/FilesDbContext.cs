using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Shared.Persistence.Storage;
using Pottmayer.Tars.Data.Relational;

namespace Pottmayer.Pandora.Modules.Files.Persistence;

internal sealed class FilesDbContext(DbContextOptions<FilesDbContext> options)
    : RelationalDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FilesDbContext).Assembly);
        modelBuilder.MapFileBlobs(FilesModule.Schema, "fil012_file_blob", "pk_fil012");
    }
}
