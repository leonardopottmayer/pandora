using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Career.Application.Drafts;

// What each draft kind proposes (car013.payload). Every field may be missing: AI fills what it found and the user
// completes the rest before approving, so validity is checked when the real row is made.

/// <summary>A company to create.</summary>
public sealed record CompanyDraft(string? Name, string? Website, string? Location);

/// <summary>A position at a company: the company is a draft of the same import (<c>companyRef</c>) or an existing one.</summary>
public sealed record PositionDraft(
    string? CompanyRef, Guid? CompanyId, string? Title, string? EmploymentType, string? WorkMode, DateOnly? StartDate,
    DateOnly? EndDate, string? Summary, IReadOnlyList<string>? Technologies);

/// <summary>A project in a position (a draft's <c>positionRef</c> or an existing one), or a personal one without either.</summary>
public sealed record ProjectDraft(
    string? PositionRef, Guid? PositionId, string? Name, string? Context, string? Role, string? Summary, string? Impact,
    DateOnly? StartDate, DateOnly? EndDate, string? Url, string? RepositoryUrl, IReadOnlyList<string>? Technologies);

/// <summary>Education, a certification, a course, a language or an award.</summary>
public sealed record CredentialDraft(
    string? Kind, string? Title, string? Institution, string? Level, DateOnly? StartDate, DateOnly? EndDate, string? Url,
    string? Details);

/// <summary>A note of the day the Assistant heard.</summary>
public sealed record LogEntryDraft(
    DateOnly? OccurredOn, string? Kind, string? Text, Guid? ProjectId, IReadOnlyList<string>? Technologies);

/// <summary>Reads and writes payloads as camelCase JSON.</summary>
public static class DraftPayloads
{
    public static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;

    public static string Write<T>(T payload) => JsonSerializer.Serialize(payload, Json);

    public static T? Read<T>(string payload) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(payload, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The payload re-written in its kind's shape, or null when it does not fit that shape.</summary>
    public static string? Normalize(string kind, JsonElement payload)
    {
        var raw = payload.GetRawText();
        return kind switch
        {
            "company" => Read<CompanyDraft>(raw) is { } c ? Write(c) : null,
            "position" => Read<PositionDraft>(raw) is { } p ? Write(p) : null,
            "project" => Read<ProjectDraft>(raw) is { } p ? Write(p) : null,
            "credential" => Read<CredentialDraft>(raw) is { } c ? Write(c) : null,
            "log-entry" => Read<LogEntryDraft>(raw) is { } l ? Write(l) : null,
            _ => null,
        };
    }
}
