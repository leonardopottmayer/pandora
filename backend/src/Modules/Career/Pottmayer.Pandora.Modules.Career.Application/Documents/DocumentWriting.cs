using System.Text;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Imports;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Application.Documents;

/// <summary>
/// What the AI sees when it writes a resume (spec §9.3): the profile header, positions and projects, achievements,
/// technologies with their time and credentials. Never a salary: the salary table is not read to build it.
/// </summary>
public sealed record ResumeContext(
    Profile? Profile, IReadOnlyList<Company> Companies, IReadOnlyList<Position> Positions, IReadOnlyList<Project> Projects,
    IReadOnlyList<Achievement> Achievements, IReadOnlyList<TechnologyDto> Technologies, IReadOnlyList<Credential> Credentials,
    IReadOnlyList<(string Title, string Text)> Pages);

/// <summary>The prompts of "Generate with AI" and "Refine", and how their answers turn into document content.</summary>
public static class DocumentWriting
{
    public const int PageMaxLength = 4_000;
    public const int InstructionsMaxLength = 2_000;

    private const string ResumeShape = """
        Answer with JSON only, no prose and no code fence, in this shape:
        { "header": { "fullName": "...", "headline": "...", "contacts": [{ "label": "Email", "value": "..." }] },
          "summary": "...",
          "sections": [
            { "kind": "experience", "items": [{ "positionId": "<id>", "title": "...", "company": "...", "period": "MM/YYYY – MM/YYYY",
                "bullets": [{ "achievementId": "<id or null>", "text": "..." }] }] },
            { "kind": "skills", "groups": [{ "label": "...", "items": ["..."] }] },
            { "kind": "education", "items": [{ "credentialId": "<id>", "title": "...", "institution": "...", "period": "..." }] },
            { "kind": "text", "title": "...", "body": "..." } ] }
        """;

    private const string LinkedInShape = """
        Answer with JSON only, no prose and no code fence, in this shape:
        { "sections": [
            { "kind": "headline", "body": "..." },
            { "kind": "about", "body": "..." },
            { "kind": "experience", "items": [{ "positionId": "<id>", "title": "...", "company": "...", "period": "MM/YYYY – MM/YYYY",
                "bullets": [{ "achievementId": "<id or null>", "text": "..." }] }] } ] }
        """;

    private const string GitHubShape = """
        Answer with JSON only, no prose and no code fence, in this shape:
        { "sections": [
            { "kind": "readme", "body": "<Markdown>" },
            { "kind": "repositories", "items": [{ "title": "<repository name>", "description": "..." }] } ] }
        """;

    private static string Platform(string kind) => kind switch
    {
        DocumentKinds.LinkedIn => $"""
            You write a professional's LinkedIn profile texts from their career records.
            {LinkedInShape}
            - headline: up to 220 characters, the role and what the person is known for.
            - about: up to 2,600 characters, first person, a few short paragraphs; the first two lines must hook the reader.
            - experience: one item per position, newest first, with its positionId; the bullets are the description's lines
              (up to 2,000 characters together), from the achievements under the position, keeping their achievementId.
            """,
        DocumentKinds.GitHub => $"""
            You write a developer's GitHub profile README and the descriptions of their pinned repositories from their career records.
            {GitHubShape}
            - readme: Markdown, short: who the person is, what they work with (the longest used technologies), what they build,
              and how to reach them (the profile's links). No invented badges, stats or links.
            - repositories: one item per project that has a repository, named after the repository (the last part of its URL),
              with a description of up to 350 characters.
            """,
        _ => $"""
            You write a professional's resume from their career records.
            {ResumeShape}
            - The header comes from the profile. Positions are experience items, newest first, with their positionId.
            - Skills group the technologies by kind, the longest used first. Education lists the credentials with their credentialId.
            - The summary is two or three lines about who the person is professionally.
            """,
    };

    private static string LanguageName(string language) => language == "en" ? "English" : "Brazilian Portuguese";

    private static string Rules(RuleSet? rules)
    {
        if (rules is null) return "";
        var text = new StringBuilder("Writing rules to follow:\n");
        if (rules.MaxPages is { } pages) text.AppendLine($"- At most {pages} printed A4 page(s): about 3 positions with 3 to 4 bullets fit one page.");
        if (rules.MinAchievementsPerPosition is not null || rules.MaxAchievementsPerPosition is not null)
            text.AppendLine($"- Each position has {rules.MinAchievementsPerPosition ?? 0} to {rules.MaxAchievementsPerPosition?.ToString() ?? "any number of"} bullets.");
        if (rules.AchievementFormat != RuleAchievementFormats.Any) text.AppendLine($"- Prefer bullets from {rules.AchievementFormat.ToUpperInvariant()} achievements.");
        if (rules.RequireMetric) text.AppendLine("- Prefer bullets that carry a number; never invent one.");
        if (rules.Instructions is { } instructions) text.AppendLine($"- The user's own rules: {instructions}");
        return text.ToString();
    }

    public static string GenerateInstruction(
        string kind, string language, RuleSet? rules, IReadOnlyList<string> highlight, string? target, string? instructions) => $"""
        {Platform(kind)}
        Write in {LanguageName(language)}.
        Rules:
        - Bullets come from the achievements listed under each position: keep the achievementId and use its text, shortened
          or reworded for the target if useful, but never add a fact, a number or a result that is not in the records.
        - A bullet that does not come from an achievement has achievementId null and uses only facts from the records.
        - Leave out what is weak or unrelated rather than padding.
        {(target is null ? "" : "- Aim the texts at the target below.")}
        {(highlight.Count == 0 ? "" : $"- These technologies must appear in the text: {string.Join(", ", highlight)}.")}
        {Rules(rules)}
        {(target is null ? "" : $"Target (the job or posting this resume is for):\n{target}")}
        {(instructions is null ? "" : $"Extra instructions for this resume: {instructions}")}
        """;

    public static string RefineInstruction(string language, RuleSet? rules) => $"""
        You edit a resume or a LinkedIn or GitHub profile. Apply the user's request to the document JSON and answer the whole
        document, as JSON only, no prose and no code fence, with the same shape and section kinds.
        Write in {LanguageName(language)}.
        Keep every achievementId, positionId and credentialId of the lines you keep. Never add a fact, a number or a result
        that is not already in the document.
        {Rules(rules)}
        """;

    /// <summary>The records as text, with the ids the answer must point at.</summary>
    public static string Context(ResumeContext c)
    {
        var text = new StringBuilder();
        if (c.Profile is { } p)
        {
            text.AppendLine($"Profile: {p.FullName} — {p.Headline}");
            foreach (var (label, value) in new[] { ("Email", p.Email), ("Phone", p.Phone), ("Location", p.Location) })
                if (value is not null) text.AppendLine($"{label}: {value}");
            foreach (var link in p.Links) text.AppendLine($"{link.Label}: {link.Url}");
        }

        string Period(DateOnly? start, DateOnly? end) => start is null ? "" : $" ({start:MM/yyyy} – {(end is null ? "now" : end.Value.ToString("MM/yyyy"))})";
        void Projects(IEnumerable<Project> projects, string indent)
        {
            foreach (var pr in projects)
            {
                text.AppendLine($"{indent}- Project {pr.Name}{Period(pr.StartDate, pr.EndDate)}");
                foreach (var (label, value) in new[] { ("Business problem", pr.Context), ("Role", pr.Role), ("Summary", pr.Summary), ("Impact", pr.Impact),
                    ("Repository", pr.RepositoryUrl), ("Site", pr.Url) })
                    if (value is not null) text.AppendLine($"{indent}  {label}: {value}");
            }
        }
        void Achievements(IEnumerable<Achievement> achievements, string indent)
        {
            foreach (var a in achievements)
                text.AppendLine($"{indent}- [achievement {a.Id}] ({a.Format}{(a.Metric is null ? "" : $", metric {a.Metric}")}) {a.Text}");
        }

        text.AppendLine("Positions:");
        foreach (var position in c.Positions.OrderByDescending(x => x.EndDate ?? DateOnly.MaxValue).ThenByDescending(x => x.StartDate))
        {
            var company = c.Companies.FirstOrDefault(x => x.Id == position.CompanyId)?.Name;
            text.AppendLine($"- [position {position.Id}] {position.Title} at {company}{Period(position.StartDate, position.EndDate)}, {position.EmploymentType}{(position.WorkMode is null ? "" : $", {position.WorkMode}")}");
            if (position.Summary is not null) text.AppendLine($"  Summary: {position.Summary}");
            Projects(c.Projects.Where(x => x.PositionId == position.Id), "  ");
            Achievements(c.Achievements.Where(x => x.PositionId == position.Id), "  ");
        }
        if (c.Projects.Any(x => x.PositionId is null))
        {
            text.AppendLine("Personal projects:");
            Projects(c.Projects.Where(x => x.PositionId is null), "");
        }
        if (c.Achievements.Any(x => x.PositionId is null))
        {
            text.AppendLine("Achievements without a position:");
            Achievements(c.Achievements.Where(x => x.PositionId is null), "");
        }
        if (c.Technologies.Count > 0)
            text.AppendLine("Technologies (kind, months used): " + string.Join(", ", c.Technologies.OrderByDescending(t => t.Months)
                .Select(t => $"{t.Name} ({t.Category}, {t.Months})")));
        if (c.Credentials.Count > 0)
        {
            text.AppendLine("Credentials:");
            foreach (var cr in c.Credentials)
                text.AppendLine($"- [credential {cr.Id}] {cr.Kind}: {cr.Title}{(cr.Level is null ? "" : $" ({cr.Level})")}{(cr.Institution is null ? "" : $", {cr.Institution}")}{Period(cr.StartDate, cr.EndDate)}");
        }
        foreach (var (title, body) in c.Pages) text.AppendLine($"Notes page \"{title}\":\n{body}");
        return text.ToString();
    }

    /// <summary>
    /// The content in an AI answer, or null when it is not a document. Ids the user does not own are dropped, so a line
    /// can only claim to come from the user's own records.
    /// </summary>
    public static DocumentContent? Parse(string answer, IReadOnlySet<Guid> knownIds)
    {
        if (DocumentContent.Parse(ImportReading.StripFence(answer)) is not { } content) return null;
        Guid? Known(Guid? id) => id is { } x && knownIds.Contains(x) ? x : null;
        return content with
        {
            Sections = [.. content.Sections.Select(s => s with
            {
                Items = s.Items?.Select(i => i with
                {
                    PositionId = Known(i.PositionId), CredentialId = Known(i.CredentialId),
                    Bullets = i.Bullets?.Select(b => b with { AchievementId = Known(b.AchievementId) }).ToList(),
                }).ToList(),
            })],
        };
    }
}
