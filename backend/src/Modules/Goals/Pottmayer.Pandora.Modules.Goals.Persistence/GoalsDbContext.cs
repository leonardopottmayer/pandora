using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Tars.Data.Relational;
using Pottmayer.Tars.Messaging.EntityFrameworkCore.Outbox;

namespace Pottmayer.Pandora.Modules.Goals.Persistence;

internal sealed class GoalsDbContext(DbContextOptions<GoalsDbContext> options) : RelationalDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GoalsDbContext).Assembly);
        // The transactional outbox lives in this context so a reminder joins the goal's own transaction (G3).
        modelBuilder.AddTarsOutbox(schema: GoalsModule.Schema);
    }
}
