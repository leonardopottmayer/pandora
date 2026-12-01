using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Application.Commands.Speak;
using Pottmayer.Pandora.Modules.Assistant.Application.Interpret;
using Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Assistant.Tests.Fakes;
using Xunit;

namespace Pottmayer.Pandora.Modules.Assistant.Tests;

public sealed class SpeakCommandHandlerTests
{
    private static readonly Guid User = Guid.NewGuid();
    private static readonly Guid Account = Guid.NewGuid();

    private static AssistantProfile Profile()
    {
        var profile = AssistantProfile.Create(User, "gemini", Account, "m", true, null, ConfirmationLevel.Balanced, TimeProvider.System);
        profile.SetPersona("Jarvis", PersonaStyle.Sarcastic, 2, null);
        profile.SetSpeech(PersonaGender.Masculine, SpeechRegister.Casual, 30, null, false);
        return profile;
    }

    private static (SpeakCommandHandler Handler, FakeSpeechClient Speech) Build(AssistantProfile profile, string language = "pt-BR")
    {
        var context = new FakeDataContext().Register<IAssistantProfileRepository>(new FakeAssistantProfileRepository(profile));
        var speech = new FakeSpeechClient();
        var handler = new SpeakCommandHandler(new FakeUnitOfWorkFactory(context), FakeExternalCredentialProvider.WithKey("k"), speech,
            FakeUserPreferencesReader.With("UTC", language), Options.Create(new AssistantOptions { SpeechModel = "tts-model" }));
        return (handler, speech);
    }

    [Fact]
    public async Task Speaks_with_the_gender_default_voice_the_account_language_and_notes_from_the_persona_without_markup()
    {
        var (handler, speech) = Build(Profile());

        var result = await handler.Handle(new SpeakCommand(new SpeakInput(User, "Você gastou **R$ 2.712**.")), CancellationToken.None);

        Assert.Equal("audio/wav", result.Value!.MimeType);
        var sent = speech.LastRequest!;
        Assert.Equal(("tts-model", "Charon", "Você gastou R$ 2.712.", "k", "pt-BR"), (sent.Model, sent.Voice, sent.Text, sent.ApiKey, sent.Language));
        Assert.Equal(
            "Accent: native Brazilian Portuguese, with natural Brazilian pronunciation and rhythm.\n" +
            "Style: dry, deadpan sarcasm.\nPace: relaxed, conversational.\nAge: sounds about 30 years old.",
            sent.Style);
    }

    [Fact]
    public async Task An_english_account_speaks_american_english_without_the_accent_note()
    {
        var (handler, speech) = Build(Profile(), language: "en");

        await handler.Handle(new SpeakCommand(new SpeakInput(User, "You spent a lot.")), CancellationToken.None);

        Assert.Equal("en-US", speech.LastRequest!.Language);
        Assert.StartsWith("Style:", speech.LastRequest.Style);
    }

    [Fact]
    public async Task Streamed_speech_hands_over_each_piece_in_order_with_the_same_request()
    {
        var (handler, speech) = Build(Profile());
        var pieces = new List<byte[]>();

        var result = await handler.Handle(new SpeakCommand(new SpeakInput(User, "oi",
            OnChunk: (chunk, _) => { pieces.Add(chunk.Pcm); return Task.CompletedTask; })), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([[1, 2], [3, 4]], pieces);
        Assert.Equal(("Charon", "pt-BR"), (speech.LastRequest!.Voice, speech.LastRequest.Language));
    }

    [Fact]
    public async Task A_voice_being_tried_wins_and_an_unknown_one_is_refused()
    {
        var (handler, speech) = Build(Profile());

        await handler.Handle(new SpeakCommand(new SpeakInput(User, "oi", Voice: "Kore")), CancellationToken.None);
        var unknown = await handler.Handle(new SpeakCommand(new SpeakInput(User, "oi", Voice: "Nobody")), CancellationToken.None);

        Assert.Equal("Kore", speech.LastRequest!.Voice);
        Assert.Equal("Assistant.UnknownVoice", unknown.Errors[0].Code);
    }

    [Fact]
    public void Long_text_is_cut_to_what_is_worth_hearing()
    {
        Assert.Equal(AssistantSpeech.MaxTextLength, AssistantSpeech.Clean(new string('a', 5000)).Length);
        Assert.Equal("Título\nlinha", AssistantSpeech.Clean("## Título\n`linha`"));
    }
}
