using Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;

/// <summary>
/// One user's assistant configuration: which chat provider, account and model interpret their language,
/// whether the assistant is on, and how readily it executes without confirming. The API key itself lives
/// in the Integrations module — this aggregate only holds the id of the account the user picked
/// (<see cref="ChatAccountId"/>), and the key is fetched from there per call, so it never holds a secret.
/// </summary>
public sealed class AssistantProfile : AggregateRoot<Guid>, IAuditable
{
    public Guid UserId { get; private set; }

    /// <summary>The chat provider key, matching the Integrations account and the AI client factory (e.g. <c>gemini</c>).</summary>
    public string ChatProvider { get; private set; } = null!;

    /// <summary>
    /// The Integrations account whose API key the chat uses. Null until the user picks one; a user with
    /// several keys at the provider decides which one the assistant spends.
    /// </summary>
    public Guid? ChatAccountId { get; private set; }

    /// <summary>The model the provider should use (e.g. a fast Gemini model). Chosen per call from here.</summary>
    public string ChatModel { get; private set; } = null!;

    public bool IsEnabled { get; private set; }

    /// <summary>Overrides the user's Identity locale for the assistant only. Null uses the account locale.</summary>
    public string? LocaleOverride { get; private set; }

    public ConfirmationLevel ConfirmationLevel { get; private set; } = null!;

    /// <summary>The name the user gives the assistant; the prompt and the screens use it.</summary>
    public string AssistantName { get; private set; } = DefaultAssistantName;

    public PersonaStyle PersonaStyle { get; private set; } = PersonaStyle.Plain;

    /// <summary>How often it jokes: 0 never, 1 rarely (the default), 2 now and then, 3 often.</summary>
    public int HumorLevel { get; private set; } = 1;

    /// <summary>Free text the user writes about the personality ("call me boss"). Null when none.</summary>
    public string? PersonaNotes { get; private set; }

    /// <summary>
    /// Whether tool results from each area go back to the model. Off, the model gets a content-free line
    /// and the result goes only to the user. All start off.
    /// </summary>
    public bool ShareAgenda { get; private set; }
    public bool ShareFinances { get; private set; }
    public bool ShareNotes { get; private set; }

    /// <summary>Tokens the assistant may spend per calendar month (in the user's zone). Null = no limit.</summary>
    public int? MonthlyTokenBudget { get; private set; }

    /// <summary>The month ("2026-11") in which the user agreed to go over the budget; null when never.</summary>
    public string? BudgetOverrideMonth { get; private set; }

    /// <summary>How it speaks of itself in gendered languages, and the voice it gets.</summary>
    public PersonaGender PersonaGender { get; private set; } = PersonaGender.Feminine;

    public SpeechRegister SpeechRegister { get; private set; } = SpeechRegister.Standard;

    /// <summary>The assistant's own age, which drives its slang and references. Null = unspecified.</summary>
    public int? PersonaAge { get; private set; }

    /// <summary>Slang and expressions the user taught it, with their meaning. Null when none.</summary>
    public string? SlangNotes { get; private set; }

    /// <summary>Whether it drops and explains an expression now and then.</summary>
    public bool ExplainSlang { get; private set; }

    /// <summary>Whether replies are spoken.</summary>
    public VoiceMode VoiceMode { get; private set; } = VoiceMode.Off;

    /// <summary>When a spoken reply plays: always, or only after the user spoke.</summary>
    public VoiceReply VoiceReply { get; private set; } = VoiceReply.WhenSpoken;

    /// <summary>One of the speech provider's voices; null uses the default for the persona's gender.</summary>
    public string? VoiceName { get; private set; }

    /// <summary>How fast spoken replies play by default, one of <see cref="VoiceSpeeds"/>; the pitch is kept.</summary>
    public decimal VoiceSpeed { get; private set; } = 1m;

    /// <summary>The playback speeds a profile may pick.</summary>
    public static readonly IReadOnlyList<decimal> VoiceSpeeds = [0.5m, 1m, 1.5m, 2m];

    public const string DefaultAssistantName = "Pandora";
    public const int MinPersonaAge = 1;
    public const int MaxPersonaAge = 120;
    public const int MaxSlangNotesLength = 1000;
    public const int MaxAssistantNameLength = 40;
    public const int MaxHumorLevel = 3;
    public const int MaxPersonaNotesLength = 500;

    public Guid? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    private AssistantProfile() { }

    /// <summary>Creates a user's first assistant profile.</summary>
    public static AssistantProfile Create(
        Guid userId,
        string chatProvider,
        Guid? chatAccountId,
        string chatModel,
        bool isEnabled,
        string? localeOverride,
        ConfirmationLevel confirmationLevel,
        TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            ChatProvider = chatProvider,
            ChatAccountId = chatAccountId,
            ChatModel = chatModel,
            IsEnabled = isEnabled,
            LocaleOverride = localeOverride,
            ConfirmationLevel = confirmationLevel,
            CreatedAt = timeProvider.GetUtcNow()
        };

    /// <summary>Replaces the mutable configuration from a settings save.</summary>
    public void Update(
        string chatProvider,
        Guid? chatAccountId,
        string chatModel,
        bool isEnabled,
        string? localeOverride,
        ConfirmationLevel confirmationLevel)
    {
        ChatProvider = chatProvider;
        ChatAccountId = chatAccountId;
        ChatModel = chatModel;
        IsEnabled = isEnabled;
        LocaleOverride = localeOverride;
        ConfirmationLevel = confirmationLevel;
    }

    /// <summary>Sets the monthly token budget; null removes it. The caller checks it is positive.</summary>
    public void SetBudget(int? monthlyTokens) => MonthlyTokenBudget = monthlyTokens;

    /// <summary>Lets the assistant go over the budget until <paramref name="month"/> ("2026-11") ends.</summary>
    public void AllowOverBudget(string month) => BudgetOverrideMonth = month;

    /// <summary>Replaces what the user shares with the model, per area.</summary>
    public void SetSharing(bool agenda, bool finances, bool notes)
    {
        ShareAgenda = agenda;
        ShareFinances = finances;
        ShareNotes = notes;
    }

    /// <summary>
    /// Replaces the spoken-reply settings. The caller checks the voice is one the provider offers and the
    /// speed one of <see cref="VoiceSpeeds"/>.
    /// </summary>
    public void SetVoice(VoiceMode mode, VoiceReply reply, string? voiceName, decimal speed = 1m)
    {
        VoiceMode = mode;
        VoiceReply = reply;
        VoiceName = voiceName;
        VoiceSpeed = speed;
    }

    /// <summary>Replaces how the persona speaks. The caller validates the age range and the glossary length.</summary>
    public void SetSpeech(PersonaGender gender, SpeechRegister register, int? age, string? slangNotes, bool explainSlang)
    {
        PersonaGender = gender;
        SpeechRegister = register;
        PersonaAge = age;
        SlangNotes = slangNotes;
        ExplainSlang = explainSlang;
    }

    /// <summary>Replaces the persona. The caller validates the lengths and range (see the Max constants).</summary>
    public void SetPersona(string assistantName, PersonaStyle style, int humorLevel, string? notes)
    {
        AssistantName = assistantName;
        PersonaStyle = style;
        HumorLevel = humorLevel;
        PersonaNotes = notes;
    }
}
