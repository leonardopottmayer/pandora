using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Shared.Persistence.Storage;
using Pottmayer.Tars.Data.Relational;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence;

internal sealed class WhiteboardsDbContext(DbContextOptions<WhiteboardsDbContext> options) : RelationalDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WhiteboardsDbContext).Assembly);
        modelBuilder.MapFileBlobs(WhiteboardsModule.Schema, "wbd006_file_blob", "pk_wbd006");
    }
}
