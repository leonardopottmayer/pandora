namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A node of a project's named tree (iterations, areas): siblings ordered by position.</summary>
public interface ITreeNode
{
    Guid Id { get; }
    Guid? ParentId { get; }
    string Name { get; }
    int Position { get; }

    void MoveTo(Guid? parentId, int position);
}
