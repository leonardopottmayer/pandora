using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// Trees (mind maps, org charts): an item's <c>tree</c> names its parent node (<c>parent</c>); a root keeps the
/// <c>layout</c> (right, both or down); <c>collapsed</c> hides a node's descendants. Only stickies, shapes and texts are
/// nodes. The web places the nodes from the root's position, so a node's own x and y do not matter.
/// </summary>
public static class BoardTrees
{
    public static readonly IReadOnlyList<string> NodeTypes = ["shape", "sticky", "text"];
    public static readonly IReadOnlyList<string> Layouts = ["right", "both", "down"];
    private static readonly string[] Keys = ["parent", "layout", "collapsed"];

    /// <summary>The first problem with the items' trees, or null.</summary>
    public static string? Check(IReadOnlyCollection<BoardItem> items, BoardCheck board)
    {
        foreach (var item in items)
        {
            if (item.Node["tree"] is not { } node) continue;
            var name = $"{item.Type.Name} {item.Id}";
            if (node is not JsonObject tree) return $"{name}: tree must be an object";
            if (!NodeTypes.Contains(item.Type.Name)) return $"{name}: only a {Json.List(NodeTypes)} can be in a tree";
            if (Json.UnknownKey(tree, Keys) is { } extra) return $"{name}: tree has no field {extra}; it takes {Json.List(Keys)}";
            if (tree["collapsed"] is { } collapsed && !Json.IsBool(collapsed)) return $"{name}: tree.collapsed must be true or false";

            var parent = tree["parent"] is { } p ? Json.AsString(p) : null;
            if (tree["parent"] is not null && string.IsNullOrEmpty(parent)) return $"{name}: tree.parent must be an item id";
            if (tree["layout"] is { } layout)
            {
                if (parent is not null) return $"{name}: only a tree's root has a layout";
                if (!Layouts.Contains(Json.AsString(layout))) return $"{name}: tree.layout must be {Json.List(Layouts)}";
            }
            if (parent is null) continue;
            if (board.Find(parent) is not { } up) return $"{name}: tree.parent {parent} is not on the board";
            if (!NodeTypes.Contains(up.Type.Name)) return $"{name}: tree.parent {parent} is a {up.Type.Name}, which cannot be a node";

            // Walking up from the node must end; a cycle would walk forever.
            var seen = new HashSet<string>(StringComparer.Ordinal) { item.Id };
            for (var at = parent; at is not null; at = board.Find(at) is { } next ? ParentOf(next) : null)
                if (!seen.Add(at)) return $"{name}: its tree parents form a cycle";
        }
        return null;
    }

    private static string? ParentOf(BoardItem item) => item.Node["tree"] is JsonObject tree ? Json.AsString(tree["parent"]) : null;
}
