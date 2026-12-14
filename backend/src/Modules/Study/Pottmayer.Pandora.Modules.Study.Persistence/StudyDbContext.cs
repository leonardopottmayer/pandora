using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Tars.Data.Relational;
using Pottmayer.Tars.Messaging.EntityFrameworkCore.Outbox;

namespace Pottmayer.Pandora.Modules.Study.Persistence;

internal sealed class StudyDbContext(DbContextOptions<StudyDbContext> options) : RelationalDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(StudyDbContext).Assembly);
        // The transactional outbox lives in this context so a reminder joins the settings' own transaction.
        modelBuilder.AddTarsOutbox(schema: StudyModule.Schema);
    }
}
