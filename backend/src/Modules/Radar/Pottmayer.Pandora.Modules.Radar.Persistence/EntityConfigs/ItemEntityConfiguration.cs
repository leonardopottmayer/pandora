using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.EntityConfigs;

internal sealed class ItemEntityConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("rdr004_item", RadarModule.Schema);

        builder.HasKey(i => i.Id).HasName("pk_rdr004");

        builder.Property(i => i.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(i => i.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(i => i.Plugin).HasColumnName("plugin").HasMaxLength(30).IsRequired();
        builder.Property(i => i.ExternalId).HasColumnName("external_id").HasMaxLength(500).IsRequired();
        builder.Property(i => i.Url).HasColumnName("url").IsRequired();
        builder.Property(i => i.UrlHash).HasColumnName("url_hash").HasMaxLength(64).IsFixedLength().IsRequired();
        builder.Property(i => i.Title).HasColumnName("title").HasMaxLength(Item.TitleMaxLength).IsRequired();
        builder.Property(i => i.Author).HasColumnName("author").HasMaxLength(Item.AuthorMaxLength);
        builder.Property(i => i.PublishedAt).HasColumnName("published_at");
        builder.Property(i => i.Excerpt).HasColumnName("excerpt").HasMaxLength(Item.ExcerptMaxLength);
        builder.Property(i => i.Content).HasColumnName("content");
        builder.Property(i => i.ContentFetchedAt).HasColumnName("content_fetched_at");
        builder.Property(i => i.ThumbnailUrl).HasColumnName("thumbnail_url");
        builder.Property(i => i.Extra).HasColumnName("extra").HasJsonConversion().IsRequired();
        builder.Property(i => i.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(i => i.UpdatedAt).HasColumnName("updated_at");
    }
}
