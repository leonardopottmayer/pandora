namespace Pottmayer.Pandora.Modules.Assistant.Application.Dtos;

/// <summary>
/// What the pipeline reports while a turn runs, for a client that streams it: <c>round</c> (a model call
/// starts, <see cref="Round"/>), <c>tool</c> (a call ended: <see cref="Tool"/>, <see cref="Status"/>, and
/// the <see cref="SentDomain"/> whose result went back to the model, if any) and <c>delta</c> (text the
/// model is writing, <see cref="Text"/>). The final reply comes as the command's result, not as an event.
/// </summary>
public sealed record AssistantStreamEvent(
    string Type,
    int? Round = null,
    string? Tool = null,
    string? Status = null,
    string? SentDomain = null,
    string? Text = null);
