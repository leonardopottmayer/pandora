using Pottmayer.Pandora.Modules.Assistant.Application.Commands.SaveProfile;
using Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Assistant.Tests.Fakes;
using Xunit;

namespace Pottmayer.Pandora.Modules.Assistant.Tests;

public sealed class SaveProfileCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 9, 3, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid User = Guid.NewGuid();

    private static readonly ExternalAccountSummaryFixture Keys = new();

    private static (SaveProfileCommandHandler Handler, FakeAssistantProfileRepository Repo) Build(
        params AssistantProfile[] seed)
    {
        var repo = new FakeAssistantProfileRepository(seed);
        var ctx = new FakeDataContext().Register<IAssistantProfileRepository>(repo);
        var reader = new FakeExternalAccountReader(Keys.Mine, Keys.MineOtherProvider, Keys.SomeoneElses);
        var handler = new SaveProfileCommandHandler(new FakeUnitOfWorkFactory(ctx), reader, new FakeSpeechClient(), new FixedTimeProvider(Now));
        return (handler, repo);
    }

    private static SaveProfileCommand Command(
        string model = "gemini-3.6-flash",
        string confirmationLevel = "balanced",
        string? localeOverride = null,
        bool isEnabled = true,
        Guid? chatAccountId = null)
        => new(new SaveProfileInput(User, "gemini", chatAccountId, model, isEnabled, localeOverride, confirmationLevel));

    private sealed class ExternalAccountSummaryFixture
    {
        public readonly Pottmayer.Pandora.Modules.Integrations.Abstractions.Models.ExternalAccountSummary Mine =
            FakeExternalAccountReader.ApiKey(User);
        public readonly Pottmayer.Pandora.Modules.Integrations.Abstractions.Models.ExternalAccountSummary MineOtherProvider =
            FakeExternalAccountReader.ApiKey(User, "openai");
        public readonly Pottmayer.Pandora.Modules.Integrations.Abstractions.Models.ExternalAccountSummary SomeoneElses =
            FakeExternalAccountReader.ApiKey(Guid.NewGuid());
    }

    [Fact]
    public async Task Creates_a_profile_when_none_exists()
    {
        var (handler, repo) = Build();

        var result = await handler.Handle(Command(localeOverride: "pt-BR"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var created = Assert.Single(repo.Added);
        Assert.Equal(User, created.UserId);
        Assert.Equal("gemini", created.ChatProvider);
        Assert.Equal("gemini-3.6-flash", created.ChatModel);
        Assert.True(created.IsEnabled);
        Assert.Equal("pt-BR", created.LocaleOverride);
        Assert.Same(ConfirmationLevel.Balanced, created.ConfirmationLevel);
        Assert.Empty(repo.Updated);
    }

    [Fact]
    public async Task Updates_the_existing_profile_instead_of_adding()
    {
        var existing = AssistantProfile.Create(
            User, "gemini", null, "old-model", isEnabled: false, null, ConfirmationLevel.Strict, new FixedTimeProvider(Now));
        var (handler, repo) = Build(existing);

        var result = await handler.Handle(Command(model: "gemini-3.6-pro", confirmationLevel: "trusting"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(repo.Added);
        var updated = Assert.Single(repo.Updated);
        Assert.Same(existing, updated);
        Assert.Equal("gemini-3.6-pro", updated.ChatModel);
        Assert.Same(ConfirmationLevel.Trusting, updated.ConfirmationLevel);
    }

    [Fact]
    public async Task Trims_the_model_and_normalizes_blank_locale_to_null()
    {
        var (handler, repo) = Build();

        var result = await handler.Handle(Command(model: "  gemini-3.6-flash  ", localeOverride: "   "), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var created = Assert.Single(repo.Added);
        Assert.Equal("gemini-3.6-flash", created.ChatModel);
        Assert.Null(created.LocaleOverride);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Fails_when_model_is_blank(string model)
    {
        var (handler, repo) = Build();

        var result = await handler.Handle(Command(model: model), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Assistant.ModelRequired", result.Errors[0].Code);
        Assert.Empty(repo.Added);
        Assert.Empty(repo.Updated);
    }

    [Fact]
    public async Task Stores_the_chosen_chat_account()
    {
        var (handler, repo) = Build();

        var result = await handler.Handle(Command(chatAccountId: Keys.Mine.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(Keys.Mine.Id, Assert.Single(repo.Added).ChatAccountId);
    }

    [Fact]
    public async Task Refuses_an_account_of_another_user()
    {
        var (handler, repo) = Build();

        var result = await handler.Handle(Command(chatAccountId: Keys.SomeoneElses.Id), CancellationToken.None);

        Assert.Equal("Assistant.ChatAccountNotFound", result.Errors[0].Code);
        Assert.Empty(repo.Added);
    }

    [Fact]
    public async Task Refuses_an_account_of_another_provider()
    {
        var (handler, repo) = Build();

        var result = await handler.Handle(Command(chatAccountId: Keys.MineOtherProvider.Id), CancellationToken.None);

        Assert.Equal("Assistant.ChatAccountMismatch", result.Errors[0].Code);
        Assert.Empty(repo.Added);
    }

    [Fact]
    public async Task Fails_when_confirmation_level_is_unknown()
    {
        var (handler, repo) = Build();

        var result = await handler.Handle(Command(confirmationLevel: "aggressive"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Assistant.UnknownConfirmationLevel", result.Errors[0].Code);
        Assert.Empty(repo.Added);
    }

    [Fact]
    public async Task Saves_the_persona_and_falls_back_to_the_factory_one()
    {
        var (handler, repo) = Build();
        var (factoryHandler, factoryRepo) = Build();

        await handler.Handle(new SaveProfileCommand(new SaveProfileInput(User, "gemini", null, "m", true, null, "balanced",
            AssistantName: "  Jarvis ", PersonaStyle: "butler", HumorLevel: 3, PersonaNotes: "me chama de chefe")), CancellationToken.None);
        await factoryHandler.Handle(Command(), CancellationToken.None);

        var (custom, factory) = (Assert.Single(repo.Added), Assert.Single(factoryRepo.Added));
        Assert.Equal("Jarvis", custom.AssistantName);
        Assert.Same(PersonaStyle.Butler, custom.PersonaStyle);
        Assert.Equal(3, custom.HumorLevel);
        Assert.Equal("me chama de chefe", custom.PersonaNotes);
        Assert.Equal("Pandora", factory.AssistantName);
        Assert.Same(PersonaStyle.Plain, factory.PersonaStyle);
        Assert.Equal(1, factory.HumorLevel);
        Assert.Null(factory.PersonaNotes);
    }

    [Theory]
    [InlineData("grumpy", 1, "Assistant.UnknownPersonaStyle")]
    [InlineData("witty", 4, "Assistant.InvalidPersona")]
    [InlineData("witty", -1, "Assistant.InvalidPersona")]
    public async Task Refuses_an_invalid_persona(string style, int humor, string code)
    {
        var (handler, repo) = Build();

        var result = await handler.Handle(new SaveProfileCommand(new SaveProfileInput(User, "gemini", null, "m", true, null, "balanced",
            PersonaStyle: style, HumorLevel: humor)), CancellationToken.None);

        Assert.Equal(code, result.Errors[0].Code);
        Assert.Empty(repo.Added);
    }

    [Fact]
    public async Task Refuses_a_name_or_notes_over_the_limit()
    {
        var (handler, repo) = Build();

        var longName = await handler.Handle(new SaveProfileCommand(new SaveProfileInput(User, "gemini", null, "m", true, null, "balanced",
            AssistantName: new string('a', 41))), CancellationToken.None);
        var longNotes = await handler.Handle(new SaveProfileCommand(new SaveProfileInput(User, "gemini", null, "m", true, null, "balanced",
            PersonaNotes: new string('a', 501))), CancellationToken.None);

        Assert.Equal("Assistant.InvalidPersona", longName.Errors[0].Code);
        Assert.Equal("Assistant.InvalidPersona", longNotes.Errors[0].Code);
        Assert.Empty(repo.Added);
    }

    [Fact]
    public async Task Saves_how_the_persona_speaks_and_defaults_to_feminine_standard()
    {
        var (handler, repo) = Build();
        var (defaultHandler, defaultRepo) = Build();

        await handler.Handle(new SaveProfileCommand(new SaveProfileInput(User, "gemini", null, "m", true, null, "balanced",
            PersonaStyle: "sarcastic", PersonaGender: "masculine", SpeechRegister: "casual", PersonaAge: 25,
            SlangNotes: "  mó = muito  ", ExplainSlang: true)), CancellationToken.None);
        await defaultHandler.Handle(Command(), CancellationToken.None);

        var custom = Assert.Single(repo.Added);
        Assert.Same(PersonaStyle.Sarcastic, custom.PersonaStyle);
        Assert.Same(PersonaGender.Masculine, custom.PersonaGender);
        Assert.Same(SpeechRegister.Casual, custom.SpeechRegister);
        Assert.Equal((25, "mó = muito", true), (custom.PersonaAge, custom.SlangNotes, custom.ExplainSlang));
        var factory = Assert.Single(defaultRepo.Added);
        Assert.Same(PersonaGender.Feminine, factory.PersonaGender);
        Assert.Same(SpeechRegister.Standard, factory.SpeechRegister);
        Assert.Null(factory.PersonaAge);
    }

    [Theory]
    [InlineData("neutral", null, null, 0)]
    [InlineData(null, "slang", null, 0)]
    [InlineData(null, null, 0, 0)]
    [InlineData(null, null, 121, 0)]
    [InlineData(null, null, null, 1001)]
    public async Task Refuses_an_invalid_way_of_speaking(string? gender, string? register, int? age, int slangLength)
    {
        var (handler, repo) = Build();

        var result = await handler.Handle(new SaveProfileCommand(new SaveProfileInput(User, "gemini", null, "m", true, null, "balanced",
            PersonaGender: gender, SpeechRegister: register, PersonaAge: age,
            SlangNotes: slangLength > 0 ? new string('a', slangLength) : null)), CancellationToken.None);

        Assert.Equal("Assistant.InvalidSpeech", result.Errors[0].Code);
        Assert.Empty(repo.Added);
    }

    [Fact]
    public async Task Saves_the_voice_and_refuses_one_the_provider_does_not_have()
    {
        var (handler, repo) = Build();
        var (otherHandler, otherRepo) = Build();

        await handler.Handle(new SaveProfileCommand(new SaveProfileInput(User, "gemini", null, "m", true, null, "balanced",
            VoiceMode: "tts", VoiceReply: "always", VoiceName: "Charon")), CancellationToken.None);
        var unknown = await otherHandler.Handle(new SaveProfileCommand(new SaveProfileInput(User, "gemini", null, "m", true, null, "balanced",
            VoiceName: "Nobody")), CancellationToken.None);

        var saved = Assert.Single(repo.Added);
        Assert.Equal((VoiceMode.Tts, VoiceReply.Always, "Charon"), (saved.VoiceMode, saved.VoiceReply, saved.VoiceName));
        Assert.Equal("Assistant.UnknownVoice", unknown.Errors[0].Code);
        Assert.Empty(otherRepo.Added);
    }

    [Fact]
    public async Task Saves_a_listed_speed_and_refuses_any_other()
    {
        var (handler, repo) = Build();
        var (otherHandler, otherRepo) = Build();

        await handler.Handle(new SaveProfileCommand(new SaveProfileInput(User, "gemini", null, "m", true, null, "balanced",
            VoiceSpeed: 1.5m)), CancellationToken.None);
        var odd = await otherHandler.Handle(new SaveProfileCommand(new SaveProfileInput(User, "gemini", null, "m", true, null, "balanced",
            VoiceSpeed: 1.25m)), CancellationToken.None);

        Assert.Equal(1.5m, Assert.Single(repo.Added).VoiceSpeed);
        Assert.Equal("Assistant.InvalidVoiceSettings", odd.Errors[0].Code);
        Assert.Empty(otherRepo.Added);
    }
}
