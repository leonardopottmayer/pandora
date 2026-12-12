using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.EntityConfigs;

internal sealed class PackEntityConfiguration : IEntityTypeConfiguration<Pack>
{
    public void Configure(EntityTypeBuilder<Pack> builder)
    {
        builder.ToTable("wbd008_pack", WhiteboardsModule.Schema);

        builder.HasKey(p => p.Id).HasName("pk_wbd008");

        builder.Property(p => p.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(p => p.Key).HasColumnName("key").HasMaxLength(Pack.KeyMaxLength).IsRequired();
        builder.Property(p => p.OwnerUserId).HasColumnName("owner_user_id");
        builder.Property(p => p.Name).HasColumnName("name").HasMaxLength(Pack.NameMaxLength).IsRequired();
        builder.Property(p => p.Description).HasColumnName("description").HasMaxLength(Pack.DescriptionMaxLength);
        builder.Property(p => p.Access).HasColumnName("access")
            .HasConversion(a => a.Value, a => PackAccess.FromValue(a)).HasMaxLength(20).IsRequired();
        builder.Property(p => p.Revision).HasColumnName("revision").IsRequired();
        builder.Property(p => p.Status).HasColumnName("status")
            .HasConversion(s => s.Value, s => PackStatus.FromValue(s)).HasMaxLength(20).IsRequired();
        builder.Property(p => p.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");

        builder.HasMany(p => p.Items).WithOne().HasForeignKey(i => i.PackId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class PackItemEntityConfiguration : IEntityTypeConfiguration<PackItem>
{
    public void Configure(EntityTypeBuilder<PackItem> builder)
    {
        builder.ToTable("wbd009_pack_item", WhiteboardsModule.Schema);

        builder.HasKey(i => i.Id).HasName("pk_wbd009");

        builder.Property(i => i.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(i => i.PackId).HasColumnName("pack_id").IsRequired();
        builder.Property(i => i.Kind).HasColumnName("kind")
            .HasConversion(k => k.Value, k => PackItemKind.FromValue(k)).HasMaxLength(20).IsRequired();
        builder.Property(i => i.Key).HasColumnName("key").HasMaxLength(PackItem.KeyMaxLength).IsRequired();
        builder.Property(i => i.Name).HasColumnName("name").HasMaxLength(PackItem.NameMaxLength).IsRequired();
        builder.Property(i => i.Tags).HasColumnName("tags").IsRequired();
        builder.Property(i => i.Category).HasColumnName("category").HasMaxLength(30);
        builder.Property(i => i.Position).HasColumnName("position").IsRequired();
        builder.Property(i => i.Data).HasColumnName("data").HasColumnType("jsonb").IsRequired();
        builder.Property(i => i.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(i => i.UpdatedAt).HasColumnName("updated_at");

        // Known to EF so a removed item is deleted before a re-added one with the same key is inserted.
        builder.HasIndex(i => new { i.PackId, i.Kind, i.Key }).IsUnique().HasDatabaseName("uq_wbd009_pack_kind_key");
    }
}

internal sealed class PackGrantEntityConfiguration : IEntityTypeConfiguration<PackGrant>
{
    public void Configure(EntityTypeBuilder<PackGrant> builder)
    {
        builder.ToTable("wbd010_pack_grant", WhiteboardsModule.Schema);

        builder.HasKey(g => new { g.PackId, g.UserId }).HasName("pk_wbd010");

        builder.Property(g => g.PackId).HasColumnName("pack_id");
        builder.Property(g => g.UserId).HasColumnName("user_id");
        builder.Property(g => g.Source).HasColumnName("source")
            .HasConversion(s => s.Value, s => PackGrantSource.FromValue(s)).HasMaxLength(20).IsRequired();
        builder.Property(g => g.GrantedAt).HasColumnName("granted_at").IsRequired();
        builder.Property(g => g.ExpiresAt).HasColumnName("expires_at");
    }
}
