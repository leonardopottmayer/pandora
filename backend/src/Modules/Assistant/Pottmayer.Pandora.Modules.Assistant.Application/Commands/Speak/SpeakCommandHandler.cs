using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Application.Dtos;
using Pottmayer.Pandora.Modules.Assistant.Application.Interpret;
using Pottmayer.Pandora.Modules.Assistant.Domain.Errors;
using Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Integrations.Abstractions.Ports;
using Pottmayer.Tars.Ai.Abstractions;
using Pottmayer.Tars.Ai.Speech.Abstractions;
using Pottmayer.Tars.Ai.Speech.Abstractions.Models;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Commands.Speak;

/// <summary>
/// Synthesizes the text with the profile's voice (or the one being tried), in the assistant's locale or else
/// the account's language, with notes built from the persona (<see cref="AssistantSpeech"/>), through the
/// chat provider's speech client and the user's key.
/// </summary>
public sealed class SpeakCommandHandler(
    IUnitOfWorkFactory factory,
    IExternalCredentialProvider credentials,
    ISpeechClientFactory speech,
    IUserPreferencesReader preferences,
    IOptions<AssistantOptions> options) : CommandHandlerBase<SpeakCommand, SpeechDto>
{
    protected override async Task<Result<SpeechDto>> HandleAsync(SpeakCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var text = AssistantSpeech.Clean(input.Text ?? string.Empty);
        if (text.Length == 0)
            return Fail(AssistantErrors.EmptyText);

        var profile = await factory.ExecuteAsync(AssistantModule.DatabaseKey, async (context, token) =>
            await context.AcquireRepository<IAssistantProfileRepository>().FindByUserAsync(input.UserId, token),
            cancellationToken: ct);
        if (profile is null || !profile.IsEnabled)
            return Fail(AssistantErrors.NotEnabled);
        if (profile.ChatAccountId is not { } accountId)
            return Fail(AssistantErrors.NoApiKey(profile.ChatProvider));
        var key = await credentials.GetApiKeyAsync(input.UserId, accountId, ct);
        if (!key.IsSuccess)
            return Fail(AssistantErrors.NoApiKey(profile.ChatProvider));

        ISpeechClient client;
        try
        {
            client = speech.GetClient(profile.ChatProvider);
        }
        catch (AiException)
        {
            return Fail(AssistantErrors.SpeechFailed);
        }

        var voice = string.IsNullOrWhiteSpace(input.Voice) ? AssistantSpeech.Voice(profile) : input.Voice.Trim();
        if (client.Voices.All(v => v.Name != voice))
            return Fail(AssistantErrors.UnknownVoice(voice));

        var locale = profile.LocaleOverride is { Length: > 0 } chosen ? chosen
            : (await preferences.GetAsync(input.UserId, ct))?.Language ?? AssistantToolContext.DefaultLocale;
        var language = AssistantSpeech.Language(locale);
        try
        {
            // ponytail: speech tokens are not recorded against the monthly budget; add a usage row if TTS gets heavy.
            var speech = new SpeechRequest(
                options.Value.SpeechModel, text, voice, AssistantSpeech.Style(profile, language), key.Value, language);
            if (input.OnChunk is { } onChunk)
            {
                // Streamed: the pieces go out as they come; the result itself carries no audio.
                await foreach (var chunk in client.StreamAsync(speech, ct))
                    await onChunk(chunk, ct);
                return Ok(new SpeechDto([], "audio/l16"));
            }

            var audio = await client.SynthesizeAsync(speech, ct);
            return Ok(new SpeechDto(audio.Data, audio.MimeType));
        }
        catch (AiException)
        {
            return Fail(AssistantErrors.SpeechFailed);
        }
    }
}
