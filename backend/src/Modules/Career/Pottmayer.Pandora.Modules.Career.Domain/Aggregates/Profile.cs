using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>The resume header (car001): one per user, created on the first save.</summary>
public sealed class Profile
{
    public const int MaxLinks = 10;

    public Guid UserId { get; private set; }
    public string? FullName { get; private set; }
    public string? Headline { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? Location { get; private set; }
    public List<ProfileLink> Links { get; private set; } = [];
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Profile() { }

    /// <summary>What a user without a saved profile sees.</summary>
    public static Profile Empty(Guid userId, TimeProvider time) => new() { UserId = userId, CreatedAt = time.GetUtcNow() };

    public Result Update(ProfileFields fields, TimeProvider time)
    {
        var links = fields.Links.Select(l => new ProfileLink(l.Label?.Trim() ?? "", l.Url?.Trim() ?? "")).ToList();
        var fullName = Text.Optional(fields.FullName);
        var headline = Text.Optional(fields.Headline);
        var email = Text.Optional(fields.Email);
        var phone = Text.Optional(fields.Phone);
        var location = Text.Optional(fields.Location);
        if (fullName?.Length > 120 || headline?.Length > 200 || email?.Length > 200 || phone?.Length > 40 || location?.Length > 120
            || links.Count > MaxLinks || links.Any(l => l.Label.Length is 0 or > 40 || !Text.IsUrl(l.Url)))
            return Result.Failure([CareerErrors.InvalidProfile]);

        (FullName, Headline, Email, Phone, Location, Links) = (fullName, headline, email, phone, location, links);
        UpdatedAt = time.GetUtcNow();
        return Result.Success();
    }
}

/// <summary>A link in the resume header: GitHub, LinkedIn, a portfolio.</summary>
public sealed record ProfileLink(string Label, string Url);

public sealed record ProfileFields(
    string? FullName, string? Headline, string? Email, string? Phone, string? Location, IReadOnlyList<ProfileLink> Links);
