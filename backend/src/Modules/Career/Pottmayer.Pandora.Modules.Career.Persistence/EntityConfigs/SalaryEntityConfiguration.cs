using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Persistence.EntityConfigs;

internal sealed class SalaryEntityConfiguration : IEntityTypeConfiguration<Salary>
{
    public void Configure(EntityTypeBuilder<Salary> builder)
    {
        builder.ToTable("car004_salary", CareerModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_car004");

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.PositionId).HasColumnName("position_id").IsRequired();
        builder.Property(x => x.EffectiveFrom).HasColumnName("effective_from").IsRequired();
        builder.Property(x => x.Amount).HasColumnName("amount").HasPrecision(14, 2).IsRequired();
        builder.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        builder.Property(x => x.Period).HasColumnName("period").HasMaxLength(20).IsRequired();
        builder.Property(x => x.Benefits).HasColumnName("benefits").HasMaxLength(1_000);
        builder.Property(x => x.Note).HasColumnName("note").HasMaxLength(1_000);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
    }
}
