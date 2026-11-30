namespace Pottmayer.Pandora.Modules.Assistant.Application.Dtos;

/// <summary>
/// The assistant's usage in the current month (<see cref="Month"/>, "2026-11", in the user's zone).
/// <see cref="Used"/> is what counts against <see cref="Budget"/> (null = no limit): prompt (cached part
/// included), output and thinking. <see cref="Turns"/> counts the messages that reached the provider.
/// <see cref="OverBudgetAllowed"/> is true when the user agreed to go over the budget this month.
/// </summary>
public sealed record AssistantUsageDto(
    string Month,
    int? Budget,
    long Used,
    long PromptTokens,
    long CachedPromptTokens,
    long CompletionTokens,
    long ThinkingTokens,
    int Turns,
    bool OverBudgetAllowed);
