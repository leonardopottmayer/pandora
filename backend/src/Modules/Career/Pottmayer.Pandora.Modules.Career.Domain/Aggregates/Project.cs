using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>A piece of work inside a position, or a personal one without a position (car005).</summary>
public sealed class Project : AggregateRoot<Guid>
{
    public const int TextMaxLength = 2_000;

    public Guid UserId { get; private set; }
    public Guid? PositionId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    /// <summary>The business problem.</summary>
    public string? Context { get; private set; }
    public string? Role { get; private set; }
    public string? Summary { get; private set; }
    public string? Impact { get; private set; }
    /// <summary>Without dates, the project counts its position's period.</summary>
    public DateOnly? StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public string? Url { get; private set; }
    public string? RepositoryUrl { get; private set; }
    public Guid? NotesPageId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Project() { }

    /// <summary>The caller checks that the position is the user's.</summary>
    public static Result<Project> Create(Guid userId, ProjectFields fields, TimeProvider time)
    {
        var project = new Project { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = time.GetUtcNow() };
        var applied = project.Apply(fields);
        return applied.IsSuccess ? Result<Project>.Success(project) : Result<Project>.Failure(applied.Errors);
    }

    public Result Update(ProjectFields fields, TimeProvider time)
    {
        var applied = Apply(fields);
        if (applied.IsSuccess) UpdatedAt = time.GetUtcNow();
        return applied;
    }

    private Result Apply(ProjectFields f)
    {
        var name = f.Name?.Trim() ?? "";
        string?[] texts = [Text.Optional(f.Context), Text.Optional(f.Summary), Text.Optional(f.Impact)];
        var role = Text.Optional(f.Role);
        var url = Text.Optional(f.Url);
        var repositoryUrl = Text.Optional(f.RepositoryUrl);
        if (name.Length is 0 or > 120 || role?.Length > 120 || texts.Any(t => t?.Length > TextMaxLength)
            || !Text.IsUrl(url) || !Text.IsUrl(repositoryUrl) || f.EndDate < f.StartDate)
            return Result.Failure([CareerErrors.InvalidProject]);

        (PositionId, Name, Context, Role, Summary, Impact) = (f.PositionId, name, texts[0], role, texts[1], texts[2]);
        (StartDate, EndDate, Url, RepositoryUrl, NotesPageId) = (f.StartDate, f.EndDate, url, repositoryUrl, f.NotesPageId);
        return Result.Success();
    }
}

public sealed record ProjectFields(
    Guid? PositionId, string Name, string? Context, string? Role, string? Summary, string? Impact, DateOnly? StartDate,
    DateOnly? EndDate, string? Url, string? RepositoryUrl, Guid? NotesPageId);
