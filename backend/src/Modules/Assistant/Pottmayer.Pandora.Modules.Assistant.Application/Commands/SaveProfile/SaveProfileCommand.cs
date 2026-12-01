using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Abstractions;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Commands.SaveProfile;

/// <summary>
/// Creates or replaces the user's assistant profile (one per user). The API key is not part of this — it
/// is stored in Integrations, and <paramref name="ChatAccountId"/> names which of the user's accounts the
/// chat uses (null leaves the assistant without a key). The persona is replaced as sent; a field left out
/// takes the factory value (<c>Pandora</c>, plain, rare humour, no notes). Sharing is replaced as sent;
/// left out, the area is not shared. A null monthly token budget means no limit.
/// </summary>
public sealed record SaveProfileInput(
    Guid UserId,
    string Provider,
    Guid? ChatAccountId,
    string Model,
    bool IsEnabled,
    string? LocaleOverride,
    string ConfirmationLevel,
    string? AssistantName = null,
    string? PersonaStyle = null,
    int? HumorLevel = null,
    string? PersonaNotes = null,
    bool ShareAgenda = false,
    bool ShareFinances = false,
    bool ShareNotes = false,
    int? MonthlyTokenBudget = null,
    string? PersonaGender = null,
    string? SpeechRegister = null,
    int? PersonaAge = null,
    string? SlangNotes = null,
    bool ExplainSlang = false,
    string? VoiceMode = null,
    string? VoiceReply = null,
    string? VoiceName = null,
    decimal? VoiceSpeed = null);

[RequiresPermission(AssistantPermissions.Profile.Update)]
public sealed class SaveProfileCommand(SaveProfileInput input)
    : CommandBase<SaveProfileInput, bool>(input);
