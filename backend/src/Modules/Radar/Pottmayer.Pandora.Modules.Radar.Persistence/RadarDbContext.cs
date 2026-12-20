using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Data.Relational;
using Pottmayer.Tars.Messaging.EntityFrameworkCore.Outbox;

namespace Pottmayer.Pandora.Modules.Radar.Persistence;

internal sealed class RadarDbContext(DbContextOptions<RadarDbContext> options) : RelationalDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RadarDbContext).Assembly);
        // The outbox lives here so a notification joins the transaction that marks its items as sent.
        modelBuilder.AddTarsOutbox(schema: RadarModule.Schema);
    }
}
