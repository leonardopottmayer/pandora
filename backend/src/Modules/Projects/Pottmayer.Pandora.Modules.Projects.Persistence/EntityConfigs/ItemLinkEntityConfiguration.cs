using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class ItemLinkEntityConfiguration : IEntityTypeConfiguration<ItemLink>
{
    public void Configure(EntityTypeBuilder<ItemLink> builder)
    {
        builder.ToTable("prj013_item_link", ProjectsModule.Schema);
        builder.HasKey(l => new { l.FromItemId, l.ToItemId, l.Kind }).HasName("pk_prj013");

        builder.Property(l => l.FromItemId).HasColumnName("from_item_id").IsRequired();
        builder.Property(l => l.ToItemId).HasColumnName("to_item_id").IsRequired();
        builder.Property(l => l.Kind).HasColumnName("kind").HasMaxLength(20).IsRequired();
        builder.Property(l => l.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(l => l.CreatedAt).HasColumnName("created_at").IsRequired();

        // Mapped so EF drops an item's links with it, both ends.
        builder.HasOne<WorkItem>().WithMany().HasForeignKey(l => l.FromItemId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<WorkItem>().WithMany().HasForeignKey(l => l.ToItemId).OnDelete(DeleteBehavior.Cascade);
    }
}
