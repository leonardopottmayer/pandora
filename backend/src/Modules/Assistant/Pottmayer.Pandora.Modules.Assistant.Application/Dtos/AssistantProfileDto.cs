namespace Pottmayer.Pandora.Modules.Assistant.Application.Dtos;

/// <summary>
/// A user's assistant configuration for the settings screen. Holds no secret — the API key stays in
/// Integrations. When the user has no profile yet, the read returns sensible defaults with
/// <see cref="IsEnabled"/> false.
/// </summary>
public sealed record AssistantProfileDto(
    string Provider,
    Guid? ChatAccountId,
    string Model,
    bool IsEnabled,
    string? LocaleOverride,
    string ConfirmationLevel,
    string AssistantName,
    string PersonaStyle,
    int HumorLevel,
    string? PersonaNotes,
    bool ShareAgenda,
    bool ShareFinances,
    bool ShareNotes,
    int? MonthlyTokenBudget,
    string PersonaGender,
    string SpeechRegister,
    int? PersonaAge,
    string? SlangNotes,
    bool ExplainSlang,
    string VoiceMode,
    string VoiceReply,
    string? VoiceName,
    decimal VoiceSpeed);
