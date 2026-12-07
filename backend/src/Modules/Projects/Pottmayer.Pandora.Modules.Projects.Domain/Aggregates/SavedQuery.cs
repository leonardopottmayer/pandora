using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A query a member saved in a project (prj022). A shared one is listed to every member; only its owner changes it.
/// The handler checks the query against the project before saving.
/// </summary>
public sealed class SavedQuery : AggregateRoot<Guid>
{
    public const int NameMaxLength = 100;

    public Guid ProjectId { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>The <see cref="Querying.Query"/> as JSON.</summary>
    public string Query { get; private set; } = "{}";

    public bool IsShared { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private SavedQuery() { }

    public static Result<SavedQuery> Create(Guid projectId, Guid ownerId, string name, Query query, bool isShared, TimeProvider timeProvider)
    {
        if (CleanName(name) is not { } clean) return Result<SavedQuery>.Failure([QueryErrors.InvalidName]);
        var now = timeProvider.GetUtcNow();
        return Result<SavedQuery>.Success(new SavedQuery
        {
            Id = Guid.CreateVersion7(), ProjectId = projectId, OwnerId = ownerId, Name = clean, Query = query.ToJson(),
            IsShared = isShared, CreatedAt = now, UpdatedAt = now,
        });
    }

    public Error? Edit(string name, Query query, bool isShared, TimeProvider timeProvider)
    {
        if (CleanName(name) is not { } clean) return QueryErrors.InvalidName;
        (Name, Query, IsShared, UpdatedAt) = (clean, query.ToJson(), isShared, timeProvider.GetUtcNow());
        return null;
    }

    public Query ReadQuery() => Querying.Query.FromJson(Query);

    public static string? CleanName(string? name) => name?.Trim() is { Length: > 0 and <= NameMaxLength } clean ? clean : null;
}
