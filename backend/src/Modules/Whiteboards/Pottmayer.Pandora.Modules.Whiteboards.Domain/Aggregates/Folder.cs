using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>A folder of the user's boards (wbd011), inside another one or at the root (<see cref="ParentId"/> null).</summary>
public sealed class Folder : AggregateRoot<Guid>
{
    public const int NameMaxLength = 100;

    public Guid UserId { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private Folder() { }

    /// <param name="parent">The folder it goes in, already checked to be the user's; null for the root.</param>
    public static Result<Folder> Create(Guid userId, Guid? parent, string name, TimeProvider timeProvider)
    {
        var clean = Names.Clean(name, NameMaxLength);
        if (clean is null) return Result<Folder>.Failure([BoardErrors.InvalidName]);
        return Result<Folder>.Success(new Folder
        {
            Id = Guid.CreateVersion7(), UserId = userId, ParentId = parent, Name = clean, CreatedAt = timeProvider.GetUtcNow(),
        });
    }

    public Error? Rename(string name)
    {
        var clean = Names.Clean(name, NameMaxLength);
        if (clean is null) return BoardErrors.InvalidName;
        Name = clean;
        return null;
    }

    /// <summary>Moves it into <paramref name="parent"/> (null: the root), unless that is the folder itself or one of its own.</summary>
    /// <param name="all">Every folder of the user, to walk up from <paramref name="parent"/>.</param>
    public Error? MoveTo(Guid? parent, IReadOnlyCollection<Folder> all)
    {
        var byId = all.ToDictionary(f => f.Id);
        for (var at = parent; at is { } id; at = byId.TryGetValue(id, out var up) ? up.ParentId : null)
            if (id == Id) return BoardErrors.FolderCycle;
        ParentId = parent;
        return null;
    }

    /// <summary>Its folder was deleted: it goes where that one was.</summary>
    public void ParentRemoved(Guid? grandparent) => ParentId = grandparent;
}
