using System.Text.Json;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

public sealed record RuleProfileDto(
    Guid Id, string Name, string Language, int? MaxPages, int? MinAchievementsPerPosition, int? MaxAchievementsPerPosition,
    string AchievementFormat, bool RequireMetric, IReadOnlyList<Guid> HighlightTechnologyIds, string? Instructions)
{
    public static RuleProfileDto From(RuleProfile p) =>
        new(p.Id, p.Name, p.Language, p.MaxPages, p.MinAchievementsPerPosition, p.MaxAchievementsPerPosition, p.AchievementFormat,
            p.RequireMetric, p.HighlightTechnologyIds, p.Instructions);
}

/// <summary><c>Content</c> is the §5.1 JSON; <c>Rules</c> the copy of the profile it followed.</summary>
public sealed record DocumentDto(
    Guid Id, string Kind, string Title, string? Note, string? Target, string? TemplateKey, string Language, RuleSet? Rules,
    Guid? RuleProfileId, JsonElement Content, string Origin, Guid? CopiedFromId, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt)
{
    public static DocumentDto From(Document d)
    {
        using var content = JsonDocument.Parse(d.Content);
        return new(d.Id, d.Kind, d.Title, d.Note, d.Target, d.TemplateKey, d.Language, d.RuleSet(), d.RuleProfileId,
            content.RootElement.Clone(), d.Origin, d.CopiedFromId, d.CreatedAt, d.UpdatedAt);
    }
}

/// <summary>What "Generate with AI" and "Refine" return: content not saved yet, and the rules it breaks.</summary>
public sealed record GeneratedDocumentDto(JsonElement Content, IReadOnlyList<Pottmayer.Pandora.Modules.Career.Domain.Services.DocumentWarning> Warnings)
{
    public static GeneratedDocumentDto From(DocumentContent content, IReadOnlyList<Pottmayer.Pandora.Modules.Career.Domain.Services.DocumentWarning> warnings)
    {
        using var json = JsonDocument.Parse(content.ToJson());
        return new(json.RootElement.Clone(), warnings);
    }
}
