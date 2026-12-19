using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Requests;

public sealed record UpdateProfileRequest(
    string? FullName, string? Headline, string? Email, string? Phone, string? Location, IReadOnlyList<ProfileLink>? Links);

public sealed record CompanyRequest(string Name, string? Website, string? Location, Guid? NotesPageId);

public sealed record PositionRequest(
    Guid CompanyId, string Title, string EmploymentType, string? WorkMode, DateOnly StartDate, DateOnly? EndDate,
    string? Summary, Guid? NotesPageId, IReadOnlyList<Guid>? TechnologyIds);

public sealed record CreateSalaryRequest(
    Guid PositionId, DateOnly EffectiveFrom, decimal Amount, string Currency, string Period, string? Benefits, string? Note);

public sealed record UpdateSalaryRequest(
    DateOnly EffectiveFrom, decimal Amount, string Currency, string Period, string? Benefits, string? Note);

public sealed record ProjectRequest(
    Guid? PositionId, string Name, string? Context, string? Role, string? Summary, string? Impact, DateOnly? StartDate,
    DateOnly? EndDate, string? Url, string? RepositoryUrl, Guid? NotesPageId, IReadOnlyList<Guid>? TechnologyIds);

public sealed record CreateTechnologyRequest(string Name, string? Category);

public sealed record UpdateTechnologyRequest(string Name, string Category);

/// <param name="OccurredOn">Null for the user's today.</param>
public sealed record CreateLogEntryRequest(
    DateOnly? OccurredOn, string Kind, string Text, Guid? PositionId, Guid? ProjectId, IReadOnlyList<Guid>? TechnologyIds);

public sealed record UpdateLogEntryRequest(
    DateOnly OccurredOn, string Kind, string Text, Guid? PositionId, Guid? ProjectId, IReadOnlyList<Guid>? TechnologyIds);

public sealed record CredentialRequest(
    string Kind, string Title, string? Institution, string? Level, DateOnly? StartDate, DateOnly? EndDate, string? Url,
    string? Details);

public sealed record ImportTextRequest(string Text);

public sealed record ImportLibraryFileRequest(Guid LibraryFileId);

/// <param name="TargetId">The record to merge into; the draft's suggested match when null.</param>
public sealed record MergeDraftRequest(Guid? TargetId);

public sealed record AchievementRequest(
    Guid? PositionId, Guid? ProjectId, string Title, string Format, string? Situation, string? Task, string? Action, string? Result,
    string? Metric, string Text, string Language, IReadOnlyList<Guid>? TechnologyIds, IReadOnlyList<Guid>? LogEntryIds);

public sealed record WriteAchievementRequest(
    string Format, string Language, IReadOnlyList<Guid>? LogEntryIds, Guid? ProjectId, Guid? PositionId, string? Notes);

public sealed record RuleProfileRequest(
    string Name, string Language, int? MaxPages, int? MinAchievementsPerPosition, int? MaxAchievementsPerPosition, string AchievementFormat,
    bool RequireMetric, IReadOnlyList<Guid>? HighlightTechnologyIds, string? Instructions);

/// <summary><c>Content</c> is the §5.1 document JSON. <c>Kind</c> and <c>CopiedFromId</c> only count on create.</summary>
public sealed record DocumentRequest(
    string Kind, string Title, string? Note, string? Target, string? TemplateKey, string Language, Guid? RuleProfileId,
    System.Text.Json.JsonElement Content, Guid? CopiedFromId, string? Origin = null);

public sealed record CheckDocumentRequest(System.Text.Json.JsonElement Content, Pottmayer.Pandora.Modules.Career.Domain.Values.RuleSet Rules);

public sealed record GenerateDocumentRequest(
    Guid? RuleProfileId, string Language, string? Target, string? Instructions, bool IncludeNotesPages, string Kind = "resume");

public sealed record RefineDocumentRequest(
    System.Text.Json.JsonElement Content, string Instruction, string Language, Pottmayer.Pandora.Modules.Career.Domain.Values.RuleSet? Rules);
