using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Domain.Services;

/// <summary>
/// The rule checks Pandora runs on a document (spec §9.1). They only warn: nothing blocks saving or exporting.
/// <c>max_pages</c> is checked by the frontend after rendering; <c>language</c> is a generation instruction.
/// </summary>
public static partial class DocumentChecks
{
    public const string AchievementsPerPosition = "achievements-per-position";
    public const string RequireMetric = "require-metric";
    public const string AchievementFormat = "achievement-format";
    public const string HighlightTechnology = "highlight-technology";

    /// <param name="achievementFormats">The user's achievements by id, with their format.</param>
    /// <param name="technologyNames">The user's technologies by id, with their name.</param>
    public static IReadOnlyList<DocumentWarning> Check(
        DocumentContent content, RuleSet rules, IReadOnlyDictionary<Guid, string> achievementFormats,
        IReadOnlyDictionary<Guid, string> technologyNames)
    {
        var warnings = new List<DocumentWarning>();
        var experience = content.Sections.Where(s => s.Kind == "experience").SelectMany(s => s.Items ?? []).ToList();
        var bullets = experience.SelectMany(i => i.Bullets ?? []).Where(b => !string.IsNullOrWhiteSpace(b.Text)).ToList();

        foreach (var item in experience)
        {
            var count = item.Bullets?.Count(b => !string.IsNullOrWhiteSpace(b.Text)) ?? 0;
            if (count < (rules.MinAchievementsPerPosition ?? 0) || count > (rules.MaxAchievementsPerPosition ?? int.MaxValue))
                warnings.Add(new(AchievementsPerPosition, item.Title ?? item.Company ?? "", count));
        }

        if (rules.RequireMetric)
            warnings.AddRange(bullets.Where(b => !HasNumber(b.Text!)).Select(b => new DocumentWarning(RequireMetric, b.Text!, null)));

        if (rules.AchievementFormat != RuleAchievementFormats.Any)
            warnings.AddRange(bullets
                .Where(b => b.AchievementId is { } id && achievementFormats.TryGetValue(id, out var format) && format != rules.AchievementFormat)
                .Select(b => new DocumentWarning(AchievementFormat, b.Text!, null)));

        var written = string.Join('\n', content.Sections.SelectMany(s => s.Groups ?? []).SelectMany(g => g.Items ?? [])
            .Concat(bullets.Select(b => b.Text!))
            .Concat(content.Sections.Select(s => s.Body).OfType<string>())
            .Concat(content.Sections.SelectMany(s => s.Items ?? []).Select(i => i.Description).OfType<string>()));
        foreach (var id in rules.HighlightTechnologyIds ?? [])
            if (technologyNames.TryGetValue(id, out var name) && !written.Contains(name, StringComparison.OrdinalIgnoreCase))
                warnings.Add(new(HighlightTechnology, name, null));

        return warnings;
    }

    /// <summary>A digit, a percent sign or a currency symbol.</summary>
    public static bool HasNumber(string text) => NumberPattern().IsMatch(text);

    [GeneratedRegex(@"\d|%|R\$|US\$|\$|€|£")]
    private static partial Regex NumberPattern();
}

/// <summary>One broken rule: which rule, what it is about (an item title, a bullet, a technology) and a count when it has one.</summary>
public sealed record DocumentWarning(string Rule, string Subject, int? Count);
