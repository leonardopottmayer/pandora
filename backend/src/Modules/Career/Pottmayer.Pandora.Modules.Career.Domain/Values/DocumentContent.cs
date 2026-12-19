using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pottmayer.Pandora.Modules.Career.Domain.Values;

/// <summary>
/// The structured document the templates render (spec §5.1). Texts are copies: the ids only say where a line came from.
/// One item and one section shape serve every kind; each kind uses the fields it needs.
/// </summary>
public sealed record DocumentContent(DocumentHeader? Header, string? Summary, IReadOnlyList<DocumentSection> Sections)
{
    public const int MaxJsonLength = 200_000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>The content from its JSON, or null when it is not a document.</summary>
    public static DocumentContent? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaxJsonLength) return null;
        try
        {
            var content = JsonSerializer.Deserialize<DocumentContent>(json, Json);
            return content is { Sections: not null } && content.Sections.All(s => !string.IsNullOrWhiteSpace(s.Kind)) ? content : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public string ToJson() => JsonSerializer.Serialize(this, Json);
}

public sealed record DocumentHeader(string? FullName, string? Headline, IReadOnlyList<DocumentContact>? Contacts);

public sealed record DocumentContact(string? Label, string? Value);

/// <summary>
/// Resume: <c>experience</c> and <c>education</c> use items, <c>skills</c> groups, <c>text</c> a title and body.
/// LinkedIn: <c>headline</c> and <c>about</c> a body, <c>experience</c> items whose bullets are the description's lines.
/// GitHub: <c>readme</c> a Markdown body, <c>repositories</c> items with a title (the repository) and a description.
/// </summary>
public sealed record DocumentSection(
    string Kind, string? Title, string? Body, IReadOnlyList<DocumentItem>? Items, IReadOnlyList<DocumentGroup>? Groups);

public sealed record DocumentItem(
    Guid? PositionId, Guid? CredentialId, string? Title, string? Company, string? Institution, string? Period,
    IReadOnlyList<DocumentBullet>? Bullets, string? Description = null);

/// <summary>A line; <c>AchievementId</c> is null when the user typed it.</summary>
public sealed record DocumentBullet(Guid? AchievementId, string? Text);

public sealed record DocumentGroup(string? Label, IReadOnlyList<string>? Items);
