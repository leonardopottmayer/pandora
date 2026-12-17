using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.EntityConfigs;

internal sealed class MarketPriceEntityConfiguration : IEntityTypeConfiguration<MarketPrice>
{
    public void Configure(EntityTypeBuilder<MarketPrice> builder)
    {
        builder.ToTable("fin026_market_price", FinancesModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_fin026");

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Source).HasColumnName("source")
            .HasConversion(s => s.Value, v => MarketSource.FromValue(v)).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Symbol).HasColumnName("symbol").HasMaxLength(40).IsRequired();
        builder.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10);
        builder.Property(x => x.PriceOn).HasColumnName("price_on").IsRequired();
        builder.Property(x => x.Value).HasColumnName("value").HasPrecision(24, 10).IsRequired();
        builder.Property(x => x.FetchedAt).HasColumnName("fetched_at").IsRequired();
    }
}
