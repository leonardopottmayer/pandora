using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Assistant.Domain.Errors;
using Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Integrations.Abstractions.Ports;
using Pottmayer.Tars.Ai.Speech.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Commands.SaveProfile;

/// <summary>
/// Upserts the user's assistant profile on (user): a first save creates it, a later save replaces the
/// mutable configuration. A chosen chat account must be one of the user's API keys at the provider.
/// </summary>
public sealed class SaveProfileCommandHandler(
    IUnitOfWorkFactory factory,
    IExternalAccountReader accounts,
    ISpeechClientFactory speech,
    TimeProvider timeProvider)
    : CommandHandlerBase<SaveProfileCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(SaveProfileCommand request, CancellationToken ct)
    {
        var input = request.Input;

        var model = input.Model?.Trim();
        if (string.IsNullOrEmpty(model))
            return Fail(AssistantErrors.ModelRequired);

        ConfirmationLevel level;
        try
        {
            level = ConfirmationLevel.FromValue(input.ConfirmationLevel);
        }
        catch (ArgumentOutOfRangeException)
        {
            return Fail(AssistantErrors.UnknownConfirmationLevel(input.ConfirmationLevel));
        }

        PersonaStyle style;
        try
        {
            style = string.IsNullOrWhiteSpace(input.PersonaStyle) ? PersonaStyle.Plain : PersonaStyle.FromValue(input.PersonaStyle.Trim());
        }
        catch (ArgumentOutOfRangeException)
        {
            return Fail(AssistantErrors.UnknownPersonaStyle(input.PersonaStyle!));
        }

        var name = string.IsNullOrWhiteSpace(input.AssistantName) ? AssistantProfile.DefaultAssistantName : input.AssistantName.Trim();
        var humor = input.HumorLevel ?? 1;
        var notes = string.IsNullOrWhiteSpace(input.PersonaNotes) ? null : input.PersonaNotes.Trim();
        if (name.Length > AssistantProfile.MaxAssistantNameLength || humor is < 0 or > AssistantProfile.MaxHumorLevel
            || notes?.Length > AssistantProfile.MaxPersonaNotesLength)
            return Fail(AssistantErrors.InvalidPersona);

        PersonaGender gender;
        SpeechRegister register;
        try
        {
            gender = string.IsNullOrWhiteSpace(input.PersonaGender) ? PersonaGender.Feminine : PersonaGender.FromValue(input.PersonaGender.Trim());
            register = string.IsNullOrWhiteSpace(input.SpeechRegister) ? SpeechRegister.Standard : SpeechRegister.FromValue(input.SpeechRegister.Trim());
        }
        catch (ArgumentOutOfRangeException)
        {
            return Fail(AssistantErrors.InvalidSpeech);
        }
        var slangNotes = string.IsNullOrWhiteSpace(input.SlangNotes) ? null : input.SlangNotes.Trim();
        if (input.PersonaAge is < AssistantProfile.MinPersonaAge or > AssistantProfile.MaxPersonaAge
            || slangNotes?.Length > AssistantProfile.MaxSlangNotesLength)
            return Fail(AssistantErrors.InvalidSpeech);

        VoiceMode voiceMode;
        VoiceReply voiceReply;
        try
        {
            voiceMode = string.IsNullOrWhiteSpace(input.VoiceMode) ? VoiceMode.Off : VoiceMode.FromValue(input.VoiceMode.Trim());
            voiceReply = string.IsNullOrWhiteSpace(input.VoiceReply) ? VoiceReply.WhenSpoken : VoiceReply.FromValue(input.VoiceReply.Trim());
        }
        catch (ArgumentOutOfRangeException)
        {
            return Fail(AssistantErrors.InvalidVoiceSettings);
        }
        var voiceName = string.IsNullOrWhiteSpace(input.VoiceName) ? null : input.VoiceName.Trim();
        if (voiceName is not null && speech.GetClient(AssistantDefaults.Provider).Voices.All(v => v.Name != voiceName))
            return Fail(AssistantErrors.UnknownVoice(voiceName));

        var voiceSpeed = input.VoiceSpeed ?? 1m;
        if (!AssistantProfile.VoiceSpeeds.Contains(voiceSpeed))
            return Fail(AssistantErrors.InvalidVoiceSettings);

        if (input.MonthlyTokenBudget is <= 0)
            return Fail(AssistantErrors.InvalidBudget);

        var provider = string.IsNullOrWhiteSpace(input.Provider) ? AssistantDefaults.Provider : input.Provider.Trim();
        var localeOverride = string.IsNullOrWhiteSpace(input.LocaleOverride) ? null : input.LocaleOverride.Trim();

        if (input.ChatAccountId is { } chatAccountId)
        {
            var account = await accounts.GetAsync(input.UserId, chatAccountId, ct);
            if (account is null)
                return Fail(AssistantErrors.ChatAccountNotFound);
            if (account.AuthKind != "api-key" || !string.Equals(account.Provider, provider, StringComparison.OrdinalIgnoreCase))
                return Fail(AssistantErrors.ChatAccountMismatch(provider));
        }

        await factory.ExecuteAsync(AssistantModule.DatabaseKey, async (context, token) =>
        {
            var repo = context.AcquireRepository<IAssistantProfileRepository>();
            var existing = await repo.FindByUserAsync(input.UserId, token);

            if (existing is null)
            {
                var profile = AssistantProfile.Create(
                    input.UserId, provider, input.ChatAccountId, model, input.IsEnabled, localeOverride, level, timeProvider);
                profile.SetPersona(name, style, humor, notes);
                profile.SetSharing(input.ShareAgenda, input.ShareFinances, input.ShareNotes);
                profile.SetBudget(input.MonthlyTokenBudget);
                profile.SetSpeech(gender, register, input.PersonaAge, slangNotes, input.ExplainSlang);
                profile.SetVoice(voiceMode, voiceReply, voiceName, voiceSpeed);
                await repo.AddAsync(profile, token);
            }
            else
            {
                existing.Update(provider, input.ChatAccountId, model, input.IsEnabled, localeOverride, level);
                existing.SetPersona(name, style, humor, notes);
                existing.SetSharing(input.ShareAgenda, input.ShareFinances, input.ShareNotes);
                existing.SetBudget(input.MonthlyTokenBudget);
                existing.SetSpeech(gender, register, input.PersonaAge, slangNotes, input.ExplainSlang);
                existing.SetVoice(voiceMode, voiceReply, voiceName, voiceSpeed);
                await repo.UpdateAsync(existing, token);
            }

            return true;
        }, cancellationToken: ct);

        return Ok(true);
    }
}
