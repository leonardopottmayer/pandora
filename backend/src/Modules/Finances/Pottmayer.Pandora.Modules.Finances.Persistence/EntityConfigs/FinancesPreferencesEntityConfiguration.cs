using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.EntityConfigs;

internal sealed class FinancesPreferencesEntityConfiguration : IEntityTypeConfiguration<FinancesPreferences>
{
    public void Configure(EntityTypeBuilder<FinancesPreferences> builder)
    {
        builder.ToTable("fin029_preferences", FinancesModule.Schema);

        builder.HasKey(p => p.UserId).HasName("pk_fin029");

        builder.Property(p => p.UserId).HasColumnName("user_id").ValueGeneratedNever();
        builder.Property(p => p.ReadReceiptsWithAi).HasColumnName("read_receipts_with_ai").IsRequired();

        builder.Property(p => p.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(p => p.CreatedBy).HasColumnName("created_by");
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");
        builder.Property(p => p.UpdatedBy).HasColumnName("updated_by");
    }
}
