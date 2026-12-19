using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Outcome = Pottmayer.Tars.Core.Primitives.Outcomes.Result;
using TextValue = Pottmayer.Pandora.Modules.Career.Domain.Values.Text;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>
/// One delivery written well (car009): STAR uses situation, task, action and result; XYZ uses result (X),
/// metric (Y) and action (Z); free uses only the text. The finished bullet is <see cref="Text"/>.
/// </summary>
public sealed class Achievement : AggregateRoot<Guid>
{
    public const int TextMaxLength = 2_000;

    public Guid UserId { get; private set; }
    public Guid? PositionId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Format { get; private set; } = string.Empty;
    public string? Situation { get; private set; }
    public string? Task { get; private set; }
    public string? Action { get; private set; }
    public string? Result { get; private set; }
    public string? Metric { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public string Language { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Achievement() { }

    /// <summary>The caller checks that the position and project are the user's.</summary>
    public static Result<Achievement> Create(Guid userId, AchievementFields fields, TimeProvider time)
    {
        var achievement = new Achievement { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = time.GetUtcNow() };
        var applied = achievement.Apply(fields);
        return applied.IsSuccess ? Result<Achievement>.Success(achievement) : Result<Achievement>.Failure(applied.Errors);
    }

    public Outcome Update(AchievementFields fields, TimeProvider time)
    {
        var applied = Apply(fields);
        if (applied.IsSuccess) UpdatedAt = time.GetUtcNow();
        return applied;
    }

    private Outcome Apply(AchievementFields f)
    {
        var title = f.Title?.Trim() ?? "";
        var text = f.Text?.Trim() ?? "";
        string?[] parts = [TextValue.Optional(f.Situation), TextValue.Optional(f.Task), TextValue.Optional(f.Action), TextValue.Optional(f.Result)];
        var metric = TextValue.Optional(f.Metric);
        if (title.Length is 0 or > 200 || text.Length is 0 or > TextMaxLength || parts.Any(p => p?.Length > TextMaxLength)
            || metric?.Length > 200 || !AchievementFormats.All.Contains(f.Format) || !AchievementLanguages.All.Contains(f.Language))
            return Outcome.Failure([CareerErrors.InvalidAchievement]);

        (PositionId, ProjectId, Title, Format, Text, Language, Metric) = (f.PositionId, f.ProjectId, title, f.Format, text, f.Language, metric);
        (Situation, Task, Action, Result) = (parts[0], parts[1], parts[2], parts[3]);
        return Outcome.Success();
    }
}

public sealed record AchievementFields(
    Guid? PositionId, Guid? ProjectId, string Title, string Format, string? Situation, string? Task, string? Action, string? Result,
    string? Metric, string Text, string Language);

/// <summary>A log entry an achievement was written from (car010).</summary>
public sealed class AchievementSource
{
    public Guid AchievementId { get; private set; }
    public Guid LogEntryId { get; private set; }

    private AchievementSource() { }

    public static AchievementSource Create(Guid achievementId, Guid logEntryId) => new() { AchievementId = achievementId, LogEntryId = logEntryId };
}
