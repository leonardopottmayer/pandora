using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.EntityConfigs;

internal sealed class BoardContentEntityConfiguration : IEntityTypeConfiguration<BoardContent>
{
    public void Configure(EntityTypeBuilder<BoardContent> builder)
    {
        builder.ToTable("wbd002_board_content", WhiteboardsModule.Schema);

        builder.HasKey(c => c.Id).HasName("pk_wbd002");

        builder.Property(c => c.Id).HasColumnName("board_id").ValueGeneratedNever();
        builder.Property(c => c.Document).HasColumnName("document").HasColumnType("jsonb").IsRequired();
        builder.Property(c => c.Version).HasColumnName("version").IsRequired();
        builder.Property(c => c.UpdatedAt).HasColumnName("updated_at").IsRequired();
    }
}
