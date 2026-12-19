using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>Named writing rules reused by documents (car014), e.g. "Backend senior EN".</summary>
public sealed class RuleProfile : AggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Language { get; private set; } = string.Empty;
    public int? MaxPages { get; private set; }
    public int? MinAchievementsPerPosition { get; private set; }
    public int? MaxAchievementsPerPosition { get; private set; }
    public string AchievementFormat { get; private set; } = RuleAchievementFormats.Any;
    public bool RequireMetric { get; private set; }
    public IReadOnlyList<Guid> HighlightTechnologyIds { get; private set; } = [];
    /// <summary>Free instructions for whoever writes with it (the user or the AI).</summary>
    public string? Instructions { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private RuleProfile() { }

    public static Result<RuleProfile> Create(Guid userId, RuleProfileFields fields, TimeProvider time)
    {
        var profile = new RuleProfile { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = time.GetUtcNow() };
        var applied = profile.Apply(fields);
        return applied.IsSuccess ? Result<RuleProfile>.Success(profile) : Result<RuleProfile>.Failure(applied.Errors);
    }

    public Result Update(RuleProfileFields fields, TimeProvider time)
    {
        var applied = Apply(fields);
        if (applied.IsSuccess) UpdatedAt = time.GetUtcNow();
        return applied;
    }

    /// <summary>The copy a document keeps.</summary>
    public RuleSet ToRuleSet() => new(Name, Language, MaxPages, MinAchievementsPerPosition, MaxAchievementsPerPosition, AchievementFormat,
        RequireMetric, HighlightTechnologyIds, Instructions);

    private Result Apply(RuleProfileFields f)
    {
        var name = f.Name?.Trim() ?? "";
        var instructions = Text.Optional(f.Instructions);
        if (name.Length is 0 or > 100 || !AchievementLanguages.All.Contains(f.Language) || !RuleAchievementFormats.All.Contains(f.AchievementFormat)
            || f.MaxPages is < 1 or > 10 || f.MinAchievementsPerPosition is < 0 or > 20 || f.MaxAchievementsPerPosition is < 1 or > 20
            || f.MinAchievementsPerPosition > f.MaxAchievementsPerPosition || instructions?.Length > 4_000 || f.HighlightTechnologyIds.Count > 50)
            return Result.Failure([CareerErrors.InvalidRuleProfile]);

        (Name, Language, MaxPages, AchievementFormat, RequireMetric, Instructions) =
            (name, f.Language, f.MaxPages, f.AchievementFormat, f.RequireMetric, instructions);
        (MinAchievementsPerPosition, MaxAchievementsPerPosition) = (f.MinAchievementsPerPosition, f.MaxAchievementsPerPosition);
        HighlightTechnologyIds = [.. f.HighlightTechnologyIds.Distinct()];
        return Result.Success();
    }
}

public sealed record RuleProfileFields(
    string Name, string Language, int? MaxPages, int? MinAchievementsPerPosition, int? MaxAchievementsPerPosition, string AchievementFormat,
    bool RequireMetric, IReadOnlyList<Guid> HighlightTechnologyIds, string? Instructions);
