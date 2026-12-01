using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Assistant.Persistence.EntityConfigs;

internal sealed class AssistantProfileEntityConfiguration : IEntityTypeConfiguration<AssistantProfile>
{
    public void Configure(EntityTypeBuilder<AssistantProfile> builder)
    {
        builder.ToTable("ast001_assistant_profile", AssistantModule.Schema);

        builder.HasKey(p => p.Id).HasName("pk_ast001");

        builder.Property(p => p.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(p => p.UserId).HasColumnName("user_id").IsRequired();

        builder.Property(p => p.ChatProvider)
               .HasColumnName("chat_provider")
               .HasMaxLength(40)
               .IsRequired();

        builder.Property(p => p.ChatAccountId).HasColumnName("chat_account_id");

        builder.Property(p => p.ChatModel)
               .HasColumnName("chat_model")
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(p => p.IsEnabled).HasColumnName("is_enabled").IsRequired();

        builder.Property(p => p.LocaleOverride)
               .HasColumnName("locale_override")
               .HasMaxLength(20);

        builder.Property(p => p.ConfirmationLevel)
               .HasColumnName("confirmation_level")
               .HasConversion(l => l.Value, v => ConfirmationLevel.FromValue(v))
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(p => p.AssistantName)
               .HasColumnName("assistant_name")
               .HasMaxLength(AssistantProfile.MaxAssistantNameLength)
               .IsRequired();

        builder.Property(p => p.PersonaStyle)
               .HasColumnName("persona_style")
               .HasConversion(s => s.Value, v => PersonaStyle.FromValue(v))
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(p => p.HumorLevel).HasColumnName("humor_level").HasColumnType("smallint").IsRequired();

        builder.Property(p => p.PersonaNotes)
               .HasColumnName("persona_notes")
               .HasMaxLength(AssistantProfile.MaxPersonaNotesLength);

        builder.Property(p => p.PersonaGender)
               .HasColumnName("persona_gender")
               .HasConversion(g => g.Value, v => PersonaGender.FromValue(v))
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(p => p.SpeechRegister)
               .HasColumnName("speech_register")
               .HasConversion(r => r.Value, v => SpeechRegister.FromValue(v))
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(p => p.PersonaAge).HasColumnName("persona_age").HasColumnType("smallint");
        builder.Property(p => p.SlangNotes).HasColumnName("slang_notes").HasMaxLength(AssistantProfile.MaxSlangNotesLength);
        builder.Property(p => p.ExplainSlang).HasColumnName("explain_slang").IsRequired();

        builder.Property(p => p.VoiceMode)
               .HasColumnName("voice_mode")
               .HasConversion(m => m.Value, v => VoiceMode.FromValue(v))
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(p => p.VoiceReply)
               .HasColumnName("voice_reply")
               .HasConversion(r => r.Value, v => VoiceReply.FromValue(v))
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(p => p.VoiceName).HasColumnName("voice_name").HasMaxLength(40);
        builder.Property(p => p.VoiceSpeed).HasColumnName("voice_speed").HasPrecision(3, 2).IsRequired();

        builder.Property(p => p.ShareAgenda).HasColumnName("share_agenda").IsRequired();
        builder.Property(p => p.ShareFinances).HasColumnName("share_finances").IsRequired();
        builder.Property(p => p.ShareNotes).HasColumnName("share_notes").IsRequired();
        builder.Property(p => p.MonthlyTokenBudget).HasColumnName("monthly_token_budget");
        builder.Property(p => p.BudgetOverrideMonth).HasColumnName("budget_override_month").HasMaxLength(7);

        builder.HasIndex(p => p.UserId)
               .HasDatabaseName("uq_ast001_user")
               .IsUnique();

        builder.Property(p => p.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(p => p.CreatedBy).HasColumnName("created_by");
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");
        builder.Property(p => p.UpdatedBy).HasColumnName("updated_by");
    }
}
