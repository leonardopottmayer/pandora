using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.EntityConfigs;

internal sealed class ChartViewEntityConfiguration : IEntityTypeConfiguration<ChartView>
{
    public void Configure(EntityTypeBuilder<ChartView> builder)
    {
        builder.ToTable("fin027_chart_view", FinancesModule.Schema);

        builder.HasKey(v => v.Id).HasName("pk_fin027");

        builder.Property(v => v.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(v => v.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(v => v.CardKey).HasColumnName("card_key").HasMaxLength(ChartView.MaxCardKeyLength).IsRequired();
        builder.Property(v => v.View).HasColumnName("view").HasMaxLength(ChartView.MaxViewLength);
        builder.Property(v => v.Collapsed).HasColumnName("collapsed");
        builder.Property(v => v.UpdatedAt).HasColumnName("updated_at").IsRequired();

        builder.HasIndex(v => new { v.UserId, v.CardKey }).IsUnique().HasDatabaseName("uq_fin027_user_card_key");
    }
}
