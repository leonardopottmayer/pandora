using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A project (prj001) and its members (prj002). Access always goes through the members, never through
/// <see cref="CreatedBy"/>: the creator is simply the first member, as admin.
/// </summary>
public sealed partial class Project : AggregateRoot<Guid>
{
    public const int NameMaxLength = 120;

    public string Key { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public ProcessTemplate Template { get; private set; } = ProcessTemplate.Basic;
    public int ItemSequence { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset? ArchivedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private readonly List<ProjectMember> _members = [];
    public IReadOnlyList<ProjectMember> Members => _members;

    private Project() { }

    public static Result<Project> Create(string key, string name, string? description, ProcessTemplate template, Guid userId, TimeProvider timeProvider)
    {
        key = key.Trim().ToUpperInvariant();
        if (!KeyPattern().IsMatch(key)) return Result<Project>.Failure([ProjectErrors.InvalidKey]);
        if (CleanName(name) is not { } clean) return Result<Project>.Failure([ProjectErrors.InvalidName]);

        var now = timeProvider.GetUtcNow();
        var project = new Project
        {
            Id = Guid.CreateVersion7(), Key = key, Name = clean, Description = CleanDescription(description),
            Template = template, CreatedBy = userId, CreatedAt = now,
        };
        project._members.Add(ProjectMember.Create(project.Id, userId, ProjectRole.Admin, now));
        return Result<Project>.Success(project);
    }

    public Error? Rename(string name, string? description, TimeProvider timeProvider)
    {
        if (CleanName(name) is not { } clean) return ProjectErrors.InvalidName;
        Name = clean;
        Description = CleanDescription(description);
        UpdatedAt = timeProvider.GetUtcNow();
        return null;
    }

    public void SetArchived(bool archived, TimeProvider timeProvider)
    {
        ArchivedAt = archived ? ArchivedAt ?? timeProvider.GetUtcNow() : null;
        UpdatedAt = timeProvider.GetUtcNow();
    }

    /// <summary>The user's role in this project, or null when they are not a member.</summary>
    public ProjectRole? RoleOf(Guid userId) => _members.FirstOrDefault(m => m.UserId == userId)?.Role;

    private static string? CleanName(string? name) =>
        name?.Trim() is { Length: > 0 and <= NameMaxLength } trimmed ? trimmed : null;

    private static string? CleanDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    [GeneratedRegex("^[A-Z][A-Z0-9]{1,9}$")]
    private static partial Regex KeyPattern();
}
