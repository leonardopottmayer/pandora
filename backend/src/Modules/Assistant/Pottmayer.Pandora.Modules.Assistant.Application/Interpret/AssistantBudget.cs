using Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Interpret;

/// <summary>
/// The monthly token budget. A month is the calendar month in the user's zone. Over the budget, the
/// assistant asks before spending more: the question is a held call of <see cref="CommandName"/>, which
/// confirming lets the user go over it until the month ends.
/// </summary>
public static class AssistantBudget
{
    /// <summary>The held call that asks to go over the budget; never offered to the model.</summary>
    public const string CommandName = "exceed_budget";

    /// <summary>From 80% of the budget on, a turn that crosses it carries a warning.</summary>
    public const double WarningShare = 0.8;

    /// <summary>
    /// The month key ("2026-11") in the user's zone and the instant it started, in UTC (Npgsql writes only
    /// UTC offsets to timestamptz).
    /// </summary>
    public static (string Month, DateTimeOffset Start) MonthOf(DateTimeOffset now, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(now, zone);
        var first = new DateTime(local.Year, local.Month, 1);
        return ($"{local:yyyy-MM}", new DateTimeOffset(first, zone.GetUtcOffset(first)).ToUniversalTime());
    }

    /// <summary>The tokens that count against the budget: the prompt (cached part included), the output and the thinking.</summary>
    public static long Used(InvocationUsage usage) => usage.PromptTokens + usage.CompletionTokens + usage.ThinkingTokens;
}
