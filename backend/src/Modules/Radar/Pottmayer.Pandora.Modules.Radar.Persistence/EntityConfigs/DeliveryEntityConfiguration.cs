using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.EntityConfigs;

internal sealed class DeliveryEntityConfiguration : IEntityTypeConfiguration<Delivery>
{
    public void Configure(EntityTypeBuilder<Delivery> builder)
    {
        builder.ToTable("rdr007_delivery", RadarModule.Schema);
        builder.HasKey(d => d.Id).HasName("pk_rdr007");
        builder.Property(d => d.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(d => d.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(d => d.RadarId).HasColumnName("radar_id").IsRequired();
        builder.Property(d => d.Kind).HasColumnName("kind").HasMaxLength(10).IsRequired();
        builder.Property(d => d.SentAt).HasColumnName("sent_at").IsRequired();
        builder.Property(d => d.RadarItemIds).HasColumnName("radar_item_ids").IsRequired();
        builder.Property(d => d.CorrelationId).HasColumnName("correlation_id");
        builder.Property(d => d.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
