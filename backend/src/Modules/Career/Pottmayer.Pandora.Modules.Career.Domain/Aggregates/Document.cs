using System.Text.Json;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using TextValue = Pottmayer.Pandora.Modules.Career.Domain.Values.Text;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>
/// A saved output (car015): a resume, the LinkedIn texts or the GitHub profile, with its content, template, a copy of the
/// rules it followed, a date and a note.
/// </summary>
public sealed class Document : AggregateRoot<Guid>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Guid UserId { get; private set; }
    public string Kind { get; private set; } = DocumentKinds.Resume;
    public string Title { get; private set; } = string.Empty;
    public string? Note { get; private set; }
    /// <summary>The job title or the posting it targets.</summary>
    public string? Target { get; private set; }
    public string? TemplateKey { get; private set; }
    public string Language { get; private set; } = string.Empty;
    /// <summary>The <see cref="RuleSet"/> it followed, as JSON; null when it followed none.</summary>
    public string? Rules { get; private set; }
    public Guid? RuleProfileId { get; private set; }
    /// <summary>The <see cref="DocumentContent"/>, as JSON.</summary>
    public string Content { get; private set; } = "{}";
    public string Origin { get; private set; } = DocumentOrigins.Manual;
    public Guid? CopiedFromId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Document() { }

    public static Result<Document> Create(Guid userId, DocumentFields fields, string origin, Guid? copiedFromId, TimeProvider time)
    {
        if (!DocumentOrigins.All.Contains(origin)) return Result<Document>.Failure([CareerErrors.InvalidDocument]);
        var document = new Document
        {
            Id = Guid.CreateVersion7(), UserId = userId, Kind = fields.Kind, Origin = origin, CopiedFromId = copiedFromId, CreatedAt = time.GetUtcNow(),
        };
        var applied = document.Apply(fields);
        return applied.IsSuccess ? Result<Document>.Success(document) : Result<Document>.Failure(applied.Errors);
    }

    /// <summary>The kind never changes.</summary>
    public Result Update(DocumentFields fields, TimeProvider time)
    {
        if (fields.Kind != Kind) return Result.Failure([CareerErrors.InvalidDocument]);
        var applied = Apply(fields);
        if (applied.IsSuccess) UpdatedAt = time.GetUtcNow();
        return applied;
    }

    public RuleSet? RuleSet() => Rules is null ? null : JsonSerializer.Deserialize<RuleSet>(Rules, Json);

    private Result Apply(DocumentFields f)
    {
        var title = f.Title?.Trim() ?? "";
        var note = TextValue.Optional(f.Note);
        var target = TextValue.Optional(f.Target);
        var content = DocumentContent.Parse(f.Content);
        var template = f.Kind == DocumentKinds.Resume ? f.TemplateKey : null;
        if (title.Length is 0 or > 200 || !DocumentKinds.All.Contains(f.Kind) || !AchievementLanguages.All.Contains(f.Language)
            || note?.Length > 2_000 || target?.Length > 8_000 || content is null
            || f.Kind == DocumentKinds.Resume && (template is null || !DocumentTemplates.All.Contains(template)))
            return Result.Failure([CareerErrors.InvalidDocument]);

        (Title, Note, Target, TemplateKey, Language) = (title, note, target, template, f.Language);
        (RuleProfileId, Rules, Content) = (f.RuleProfileId, f.Rules is null ? null : JsonSerializer.Serialize(f.Rules, Json), content.ToJson());
        return Result.Success();
    }
}

/// <summary><c>Rules</c> is the copy to keep; the handler takes it from the profile or from the document it copies.</summary>
public sealed record DocumentFields(
    string Kind, string Title, string? Note, string? Target, string? TemplateKey, string Language, Guid? RuleProfileId, RuleSet? Rules,
    string Content);
