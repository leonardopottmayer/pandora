namespace Pottmayer.Pandora.Modules.Career.Domain.Values;

/// <summary>
/// A rule profile's rules, as a document keeps them (car015.rules): a copy, so editing the profile later does not change
/// what a saved document says it followed.
/// </summary>
public sealed record RuleSet(
    string Name, string Language, int? MaxPages, int? MinAchievementsPerPosition, int? MaxAchievementsPerPosition,
    string AchievementFormat, bool RequireMetric, IReadOnlyList<Guid> HighlightTechnologyIds, string? Instructions);
