namespace Pottmayer.Pandora.Modules.Assistant.Abstractions;

/// <summary>Configuration for the Assistant module (bound from the <c>Pandora:Assistant</c> section).</summary>
public sealed class AssistantOptions
{
    public const string SectionName = "Pandora:Assistant";

    /// <summary>
    /// How many prior messages of the active conversation are re-sent to the model as context on each
    /// turn, so a follow-up ("sim", "muda pra 11h") is understood. Caps token cost and how much of the
    /// conversation leaves for the provider; the active-conversation window (idle timeout) bounds it in
    /// time. Default 10.
    /// </summary>
    public int HistoryMessageLimit { get; set; } = 10;

    /// <summary>
    /// How much the model may reason before each round: <c>minimal</c>, <c>low</c>, <c>medium</c> or
    /// <c>high</c>. Less is faster and spends fewer (output-billed) tokens; measured, <c>minimal</c> roughly halves the time with the same choices. Empty uses the model's default.
    /// </summary>
    public string? Reasoning { get; set; } = "minimal";

    /// <summary>The text-to-speech model that speaks the replies. The lite model measured fastest (~3.5 s a sentence).</summary>
    public string SpeechModel { get; set; } = "gemini-3.8-flash-lite-tts";
}
