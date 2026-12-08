using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class ItemRevisionEntityConfiguration : IEntityTypeConfiguration<ItemRevision>
{
    public void Configure(EntityTypeBuilder<ItemRevision> builder)
    {
        builder.ToTable("prj015_item_history", ProjectsModule.Schema);
        builder.HasKey(r => r.Id).HasName("pk_prj015");

        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.ItemId).HasColumnName("item_id").IsRequired();
        builder.Property(r => r.ChangedBy).HasColumnName("changed_by").IsRequired();
        builder.Property(r => r.ChangedAt).HasColumnName("changed_at").IsRequired();
        builder.Property(r => r.Changes).HasColumnName("changes").HasColumnType("jsonb").IsRequired();
    }
}
