using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Assistant.Domain.Errors;

public static class AssistantErrors
{
    public static Error TextCompletionFailed =>
        Error.Validation("Assistant.TextCompletionFailed", "The AI could not generate text right now. Try again shortly.");

    public static Error ModelRequired =>
        Error.Validation("Assistant.ModelRequired", "A chat model is required.");

    public static Error UnknownConfirmationLevel(string value) =>
        Error.Validation("Assistant.UnknownConfirmationLevel", $"Confirmation level '{value}' is not valid.");

    public static Error UnknownPersonaStyle(string value) =>
        Error.Validation("Assistant.UnknownPersonaStyle", $"Persona style '{value}' is not valid.");

    public static Error InvalidPersona =>
        Error.Validation("Assistant.InvalidPersona",
            "The name takes up to 40 characters, the humour level goes from 0 to 3 and the notes up to 500 characters.");

    public static Error InvalidSpeech =>
        Error.Validation("Assistant.InvalidSpeech",
            "Gender is feminine or masculine, the register formal, standard or casual, the age from 1 to 120 and the slang glossary up to 1000 characters.");

    public static Error SpeechFailed =>
        Error.Validation("Assistant.SpeechFailed", "The voice could not be generated right now. Try again shortly.");

    public static Error UnknownVoice(string voice) =>
        Error.Validation("Assistant.UnknownVoice", $"Voice '{voice}' is not one the assistant can use.");

    public static Error InvalidVoiceSettings =>
        Error.Validation("Assistant.InvalidVoiceSettings", "The voice mode is off or tts, the reply always or when-spoken, and the speed 0.5, 1, 1.5 or 2.");

    public static Error InvalidBudget =>
        Error.Validation("Assistant.InvalidBudget", "The monthly token budget must be a positive number, or empty for no limit.");

    public static Error NotEnabled =>
        Error.Validation("Assistant.NotEnabled", "The assistant is not enabled. Turn it on in settings first.");

    public static Error NoApiKey(string provider) =>
        Error.Validation("Assistant.NoApiKey", $"No '{provider}' key is selected for the assistant, or it was disconnected. Pick one in the assistant settings.");

    public static Error ChatAccountNotFound =>
        Error.Validation("Assistant.ChatAccountNotFound", "The selected account was not found among your connections.");

    public static Error ChatAccountMismatch(string provider) =>
        Error.Validation("Assistant.ChatAccountMismatch", $"The selected account is not a '{provider}' API key.");

    public static Error EmptyText =>
        Error.Validation("Assistant.EmptyText", "Say something for the assistant to interpret.");

    public static Error InvocationNotFound =>
        Error.NotFound("Assistant.InvocationNotFound", "That interpretation was not found.");

    public static Error NotPendingConfirmation =>
        Error.Validation("Assistant.NotPendingConfirmation", "That interpretation is not awaiting confirmation.");

    public static Error ConfirmationExpired =>
        Error.Validation("Assistant.ConfirmationExpired", "This confirmation has expired. Ask again.");
}
