using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A node of a project's area tree (prj009), such as <c>Backend › Identity</c>. The tree rules (sibling names, no
/// move under itself) need the other nodes, so the handlers check them.
/// </summary>
public sealed class Area : AggregateRoot<Guid>, ITreeNode
{
    public Guid ProjectId { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int Position { get; private set; }

    private Area() { }

    public static Result<Area> Create(Guid projectId, Guid? parentId, string name, int position)
    {
        var area = new Area { Id = Guid.CreateVersion7(), ProjectId = projectId, ParentId = parentId, Position = position };
        return area.Rename(name) is { } error ? Result<Area>.Failure([error]) : Result<Area>.Success(area);
    }

    public Error? Rename(string name)
    {
        if (ItemType.CleanName(name) is not { } clean) return AreaErrors.InvalidName;
        Name = clean;
        return null;
    }

    public void MoveTo(Guid? parentId, int position) => (ParentId, Position) = (parentId, position);
}
