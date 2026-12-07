using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A release of a project (prj011): a name unique in the project (the handler checks it), an optional target date and
/// a state. An item belongs to at most one release.
/// </summary>
public sealed class Release : AggregateRoot<Guid>
{
    public const string Planned = "planned";
    public const string Released = "released";
    public const string Archived = "archived";
    public const int DescriptionMaxLength = 2000;

    private static readonly string[] States = [Planned, Released, Archived];

    public Guid ProjectId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateOnly? TargetDate { get; private set; }
    public string State { get; private set; } = Planned;
    public string? Description { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Release() { }

    /// <param name="state">Null starts it planned.</param>
    public static Result<Release> Create(
        Guid projectId, string name, DateOnly? targetDate, string? state, string? description, TimeProvider timeProvider)
    {
        var release = new Release { Id = Guid.CreateVersion7(), ProjectId = projectId, CreatedAt = timeProvider.GetUtcNow() };
        return release.Edit(name, targetDate, state, description) is { } error
            ? Result<Release>.Failure([error])
            : Result<Release>.Success(release);
    }

    /// <summary>The name as stored (trimmed), or null when it is not 1 to 60 characters.</summary>
    public static string? CleanName(string? name) => ItemType.CleanName(name);

    /// <summary>Sets every field; a null <paramref name="state"/> keeps the current one. Changes nothing on error.</summary>
    public Error? Edit(string name, DateOnly? targetDate, string? state, string? description)
    {
        if (CleanName(name) is not { } clean) return ReleaseErrors.InvalidName;
        if (state is not null && !States.Contains(state)) return ReleaseErrors.InvalidState;
        var cleanDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (cleanDescription is { Length: > DescriptionMaxLength }) return ReleaseErrors.InvalidDescription;

        (Name, TargetDate, State, Description) = (clean, targetDate, state ?? State, cleanDescription);
        return null;
    }
}
