using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>Education, a certification, a course, a language or an award (car011).</summary>
public sealed class Credential : AggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Institution { get; private set; }
    /// <summary>A degree, a grade or a language level ("B2", "fluent").</summary>
    public string? Level { get; private set; }
    public DateOnly? StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public string? Url { get; private set; }
    public string? Details { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Credential() { }

    public static Result<Credential> Create(Guid userId, CredentialFields fields, TimeProvider time)
    {
        var credential = new Credential { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = time.GetUtcNow() };
        var applied = credential.Apply(fields);
        return applied.IsSuccess ? Result<Credential>.Success(credential) : Result<Credential>.Failure(applied.Errors);
    }

    public Result Update(CredentialFields fields, TimeProvider time)
    {
        var applied = Apply(fields);
        if (applied.IsSuccess) UpdatedAt = time.GetUtcNow();
        return applied;
    }

    private Result Apply(CredentialFields f)
    {
        var title = f.Title?.Trim() ?? "";
        var institution = Text.Optional(f.Institution);
        var level = Text.Optional(f.Level);
        var url = Text.Optional(f.Url);
        var details = Text.Optional(f.Details);
        if (title.Length is 0 or > 200 || !CredentialKinds.All.Contains(f.Kind) || institution?.Length > 200
            || level?.Length > 60 || !Text.IsUrl(url) || details?.Length > 2_000 || f.EndDate < f.StartDate)
            return Result.Failure([CareerErrors.InvalidCredential]);

        (Kind, Title, Institution, Level) = (f.Kind, title, institution, level);
        (StartDate, EndDate, Url, Details) = (f.StartDate, f.EndDate, url, details);
        return Result.Success();
    }
}

public sealed record CredentialFields(
    string Kind, string Title, string? Institution, string? Level, DateOnly? StartDate, DateOnly? EndDate, string? Url,
    string? Details);
