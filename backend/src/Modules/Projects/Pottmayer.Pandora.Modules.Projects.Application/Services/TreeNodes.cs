using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>The rules every named tree of a project shares (iterations, areas): paths, subtrees, sibling names and moves.</summary>
public static class TreeNodes
{
    public const string PathSeparator = " › ";

    public static IReadOnlyList<T> ChildrenOf<T>(IReadOnlyList<T> all, Guid? parentId) where T : ITreeNode =>
        [.. all.Where(n => n.ParentId == parentId).OrderBy(n => n.Position)];

    /// <summary>The node and every node below it.</summary>
    public static IReadOnlyList<T> Subtree<T>(IReadOnlyList<T> all, T node) where T : ITreeNode =>
        [node, .. ChildrenOf(all, node.Id).SelectMany(c => Subtree(all, c))];

    /// <summary>Whether a sibling under <paramref name="parentId"/> other than <paramref name="exceptId"/> has the name, ignoring case.</summary>
    public static bool NameTaken<T>(IReadOnlyList<T> all, Guid? parentId, string name, Guid? exceptId) where T : ITreeNode =>
        all.Any(n => n.ParentId == parentId && n.Id != exceptId && string.Equals(n.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>The names from the top down, such as <c>2026 › Q4 › Sprint 23</c>; null for no node.</summary>
    public static string? PathOf<T>(IReadOnlyList<T> all, Guid? id) where T : ITreeNode
    {
        var names = new List<string>();
        for (var current = all.FirstOrDefault(n => n.Id == id); current is not null;
             current = all.FirstOrDefault(n => n.Id == current.ParentId))
            names.Insert(0, current.Name);
        return names.Count == 0 ? null : string.Join(PathSeparator, names);
    }

    /// <summary>A new parent must be a node of the tree, and not the node itself or one below it; null is the top.</summary>
    public static bool IsValidParent<T>(IReadOnlyList<T> all, T node, Guid? parentId) where T : ITreeNode =>
        parentId is not { } id || (all.Any(n => n.Id == id) && Subtree(all, node).All(n => n.Id != id));

    /// <summary>Puts <paramref name="node"/> at <paramref name="position"/> under <paramref name="parentId"/>, renumbering both sibling lists.</summary>
    public static void Move<T>(IReadOnlyList<T> all, T node, Guid? parentId, int position) where T : ITreeNode
    {
        var oldParentId = node.ParentId;
        var siblings = ChildrenOf(all, parentId).Where(n => n.Id != node.Id).ToList();
        siblings.Insert(Math.Clamp(position, 0, siblings.Count), node);
        for (var i = 0; i < siblings.Count; i++) siblings[i].MoveTo(parentId, i);
        if (oldParentId != parentId) CloseGap(all, oldParentId, null);
    }

    /// <summary>Renumbers the children of <paramref name="parentId"/>, leaving <paramref name="removedId"/> out.</summary>
    public static void CloseGap<T>(IReadOnlyList<T> all, Guid? parentId, Guid? removedId) where T : ITreeNode
    {
        var siblings = ChildrenOf(all, parentId).Where(n => n.Id != removedId).ToList();
        for (var i = 0; i < siblings.Count; i++) siblings[i].MoveTo(parentId, i);
    }
}
