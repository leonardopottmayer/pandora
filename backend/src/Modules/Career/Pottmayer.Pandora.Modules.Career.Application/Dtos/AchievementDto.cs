using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

public sealed record AchievementDto(
    Guid Id, Guid? PositionId, Guid? ProjectId, string Title, string Format, string? Situation, string? Task, string? Action,
    string? Result, string? Metric, string Text, string Language, IReadOnlyList<Guid> TechnologyIds, IReadOnlyList<Guid> LogEntryIds,
    DateTimeOffset CreatedAt)
{
    public static AchievementDto From(Achievement a, IReadOnlyList<Guid> technologyIds, IReadOnlyList<Guid> logEntryIds) =>
        new(a.Id, a.PositionId, a.ProjectId, a.Title, a.Format, a.Situation, a.Task, a.Action, a.Result, a.Metric, a.Text, a.Language,
            technologyIds, logEntryIds, a.CreatedAt);
}

/// <summary>What "Write with AI" proposes; nothing is saved. <see cref="Missing"/> are questions for the user.</summary>
public sealed record AchievementProposalDto(
    string Title, string? Situation, string? Task, string? Action, string? Result, string? Metric, string Text,
    IReadOnlyList<string> Missing);
