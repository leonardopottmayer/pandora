using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// Trees (W3): mind maps, org charts, work breakdowns. A node names its parent node in <c>treeParent</c> (D1), the root
/// keeps the layout in <c>treeLayout</c>, <c>collapsed</c> hides a node's descendants. <see cref="Layout"/> places every
/// node from its root's position (D2), siblings in the order they have on the cross axis (D3), as the web's
/// <c>engine/tree.ts</c> does.
/// </summary>
public static class BoardTrees
{
    public static readonly IReadOnlyList<string> Layouts = ["right", "both", "down"];

    /// <summary>The colors a mind map's branches take in turn (D4): the palette without its neutrals.</summary>
    public static readonly IReadOnlyList<string> BranchColors =
        ["blue", "green", "orange", "purple", "red", "cyan", "pink", "lime", "yellow"];

    private const double LevelAcross = 80;
    private const double LevelDown = 60;
    private const double SiblingGap = 20;

    public static bool CanBeNode(JsonObject item) =>
        BoardDocument.AsString(item["type"]) is BoardItems.Sticky or BoardItems.Shape or BoardStyle.Text;

    public static string? ParentOf(JsonObject item) =>
        BoardDocument.AsString(item["treeParent"]) is { Length: > 0 } id ? id : null;

    public static string LayoutOf(JsonObject root) =>
        BoardDocument.AsString(root["treeLayout"]) is { } layout && Layouts.Contains(layout) ? layout : "right";

    /// <summary>The first problem with the tree fields, or null. <paramref name="items"/> holds every item by id.</summary>
    public static string? Check(IReadOnlyDictionary<string, JsonObject> items)
    {
        foreach (var (id, item) in items)
        {
            var node = item["treeParent"] is not null || item["treeLayout"] is not null || item["collapsed"] is not null;
            if (!node) continue;
            if (!CanBeNode(item)) return $"{id}: only sticky notes, shapes and text are tree nodes";
            if (item["treeParent"] is not null)
            {
                if (ParentOf(item) is not { } parentId) return $"{id}: treeParent must be an item id";
                if (!items.TryGetValue(parentId, out var parent)) return $"{id}: treeParent {parentId} is not on the board";
                if (!CanBeNode(parent)) return $"{id}: treeParent {parentId} is not a sticky note, a shape or text";
                if (item["treeLayout"] is not null) return $"{id}: treeLayout is for a tree's root";
            }

            if (item["treeLayout"] is { } layout && !Layouts.Contains(BoardDocument.AsString(layout) ?? string.Empty))
                return $"{id}: treeLayout must be right, both or down";
            if (item["collapsed"] is { } collapsed && collapsed.GetValueKind() is not (System.Text.Json.JsonValueKind.True or System.Text.Json.JsonValueKind.False))
                return $"{id}: collapsed must be true or false";
            var seen = new HashSet<string>(StringComparer.Ordinal) { id };
            for (var up = ParentOf(item); up is not null; up = items.TryGetValue(up, out var next) ? ParentOf(next) : null)
                if (!seen.Add(up)) return $"{id}: its tree parents form a cycle";
        }

        return null;
    }

    /// <summary>Every node below the given ones, at any depth (not the given ones themselves).</summary>
    public static HashSet<string> Descendants(IReadOnlyDictionary<string, JsonObject> items, IEnumerable<string> ids)
    {
        var children = ChildrenById(items.Values);
        var found = new HashSet<string>(StringComparer.Ordinal);
        var stack = new Stack<string>(ids);
        while (stack.Count > 0)
            if (children.TryGetValue(stack.Pop(), out var list))
                foreach (var child in list)
                    if (found.Add(BoardDocument.AsString(child["id"])!)) stack.Push(BoardDocument.AsString(child["id"])!);
        return found;
    }

    /// <summary>
    /// A new node of <paramref name="parent"/>, before it is laid out: its shape, size and style when not given (the
    /// parent's, or the catalog's next shape, D4's branch color for a child of a mind map's root), and a place after
    /// its last sibling (in <c>both</c>, on the side of the root with fewer children).
    /// </summary>
    public static void Prepare(JsonObject node, JsonObject parent, NewBoardItem n, IReadOnlyDictionary<string, JsonObject> items)
    {
        var siblings = ChildrenById(items.Values).GetValueOrDefault(BoardDocument.AsString(parent["id"])!) ?? [];
        var sameType = BoardDocument.AsString(node["type"]) == BoardDocument.AsString(parent["type"]);
        if (sameType)
        {
            var parentShape = BoardDocument.AsString(parent["shape"]);
            var next = ShapeCatalog.Find(parentShape)?.Child;
            var shape = n.Shape ?? next ?? parentShape;
            if (shape is not null) node["shape"] = shape;
            var info = ShapeCatalog.Find(shape);
            var same = shape == parentShape;
            if (n.W is null) node["w"] = same ? parent["w"]!.DeepClone() : info?.W ?? node["w"]!.DeepClone();
            if (n.H is null) node["h"] = same ? parent["h"]!.DeepClone() : info?.H ?? node["h"]!.DeepClone();
            if (same && parent["style"] is JsonObject parentStyle && node["style"] is JsonObject style)
                foreach (var (key, value) in parentStyle)
                    if (!(key == "fill" && n.Fill is not null) && !(key == "stroke" && n.Stroke is not null)) style[key] = value?.DeepClone();
            if (!same && info is not null && node["style"] is JsonObject fresh)
            {
                if (n.Fill is null) fresh["fill"] = info.Fill ?? "white";
                if (n.Stroke is null && BoardDocument.AsString(node["type"]) == BoardItems.Shape) fresh["stroke"] = info.Stroke ?? "gray";
            }
        }

        var root = RootOf(parent, items);
        // A new root takes the layout its shape suggests: an org chart grows down.
        if (root["treeLayout"] is null)
            root["treeLayout"] = BoardDocument.AsString(root["shape"])?.StartsWith("org.", StringComparison.Ordinal) == true ? "down" : "right";
        // Below the root's children a branch keeps its color, whatever the shape.
        if (ParentOf(parent) is not null && n.Stroke is null && parent["style"]?["stroke"] is { } branchColor
            && node["style"] is JsonObject inherit && BoardDocument.AsString(node["type"]) == BoardItems.Shape)
            inherit["stroke"] = branchColor.DeepClone();
        if (ParentOf(parent) is null && LayoutOf(root) != "down" && n.Stroke is null && node["style"] is JsonObject branch
            && BoardDocument.AsString(node["type"]) == BoardItems.Shape)
            branch["stroke"] = BranchColors[siblings.Count % BranchColors.Count];

        if (n.X is not null && n.Y is not null) return;
        var down = LayoutOf(root) == "down";
        Num(parent, "x", out var px);
        Num(parent, "y", out var py);
        Num(parent, "w", out var pw);
        Num(parent, "h", out var ph);
        Num(node, "w", out var w);
        Num(node, "h", out var h);
        // In both, a child of the root goes to the side with fewer; deeper ones stay on their parent's side.
        var both = LayoutOf(root) == "both";
        var isRoot = ParentOf(parent) is null;
        var middle = Center(root, "x");
        bool OnLeft(JsonObject s) => Center(s, "x") < middle;
        var left = both && (isRoot ? siblings.Count(s => !OnLeft(s)) > siblings.Count(OnLeft) : OnLeft(parent));
        var last = siblings.Where(s => !both || !isRoot || OnLeft(s) == left)
            .Select(s => Center(s, down ? "x" : "y")).DefaultIfEmpty(Center(parent, down ? "x" : "y")).Max();
        // A hair past the last sibling, so the layout keeps it last.
        node["x"] = down ? last + 1 - w / 2 : left ? px - w - 1 : px + pw + 1;
        node["y"] = down ? py + ph + 1 : last + 1 - h / 2;
    }

    /// <summary>
    /// A root just set to <c>both</c>: every other child, in order, goes to the left, so the layout splits them.
    /// The engine's <c>balanceBoth</c> does the same.
    /// </summary>
    public static void Balance(JsonObject root, IEnumerable<JsonObject> items)
    {
        var kids = ChildrenById(items).GetValueOrDefault(BoardDocument.AsString(root["id"])!) ?? [];
        double V(JsonObject i, string f) => Num(i, f, out var v) ? v : 0;
        var middle = V(root, "x") + V(root, "w") / 2;
        var ordered = kids.OrderBy(k => V(k, "y") + V(k, "h") / 2).ThenBy(k => V(k, "x") + V(k, "w") / 2).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var kid = ordered[i];
            var center = V(kid, "x") + V(kid, "w") / 2;
            var left = i % 2 == 1;
            if (left == center < middle) continue;
            kid["x"] = Math.Round(2 * middle - center - V(kid, "w") / 2, 2);
        }
    }

    /// <summary>Lays out every tree on the board (D2); a node moves only when its place changes.</summary>
    public static void Layout(JsonObject document)
    {
        var items = BoardDocument.Items(document).OfType<JsonObject>().ToList();
        var byId = items.ToDictionary(i => BoardDocument.AsString(i["id"]) ?? string.Empty, StringComparer.Ordinal);
        var children = ChildrenById(items);
        foreach (var (parentId, _) in children)
        {
            if (!byId.TryGetValue(parentId, out var root) || ParentOf(root) is { } up && byId.ContainsKey(up)) continue;
            foreach (var (id, (x, y)) in LayoutTree(root, children))
            {
                var node = byId[id];
                if (!Num(node, "x", out var ox) || Math.Abs(ox - x) > 0.001) node["x"] = Math.Round(x, 2);
                if (!Num(node, "y", out var oy) || Math.Abs(oy - y) > 0.001) node["y"] = Math.Round(y, 2);
            }
        }
    }

    /// <summary>The positions of the root's visible descendants; the root stays where it is.</summary>
    public static Dictionary<string, (double X, double Y)> LayoutTree(JsonObject root, IReadOnlyDictionary<string, List<JsonObject>> children)
    {
        var layout = LayoutOf(root);
        var down = layout == "down";
        double W(JsonObject i) => Num(i, "w", out var v) ? v : 0;
        double H(JsonObject i) => Num(i, "h", out var v) ? v : 0;
        double X(JsonObject i) => Num(i, "x", out var v) ? v : 0;
        double Y(JsonObject i) => Num(i, "y", out var v) ? v : 0;
        double Z(JsonObject i) => Num(i, "z", out var v) ? v : 0;
        double Cross(JsonObject i) => down ? W(i) : H(i);
        double Main(JsonObject i) => down ? H(i) : W(i);
        double CrossCenter(JsonObject i) => down ? X(i) + W(i) / 2 : Y(i) + H(i) / 2;
        var level = down ? LevelDown : LevelAcross;
        List<JsonObject> Open(JsonObject i) =>
            i["collapsed"]?.GetValueKind() == System.Text.Json.JsonValueKind.True
                ? []
                : [.. (children.GetValueOrDefault(BoardDocument.AsString(i["id"])!) ?? []).OrderBy(CrossCenter).ThenBy(Z)];

        var extents = new Dictionary<JsonObject, double>(ReferenceEqualityComparer.Instance);
        double Extent(JsonObject i)
        {
            if (extents.TryGetValue(i, out var e)) return e;
            var kids = Open(i);
            var sum = kids.Sum(Extent) + SiblingGap * (kids.Count - 1);
            return extents[i] = Math.Max(Cross(i), kids.Count > 0 ? sum : 0);
        }

        var output = new Dictionary<string, (double, double)>(StringComparer.Ordinal);
        void PlaceKids(double parentMain, double parentMainSize, double center, List<JsonObject> kids, int dir)
        {
            var total = kids.Sum(Extent) + SiblingGap * (kids.Count - 1);
            var at = center - total / 2;
            foreach (var kid in kids)
            {
                var e = Extent(kid);
                var kidMain = dir > 0 ? parentMain + parentMainSize + level : parentMain - level - Main(kid);
                var kidCenter = at + e / 2;
                output[BoardDocument.AsString(kid["id"])!] = down ? (kidCenter - W(kid) / 2, kidMain) : (kidMain, kidCenter - H(kid) / 2);
                PlaceKids(kidMain, Main(kid), kidCenter, Open(kid), dir);
                at += e + SiblingGap;
            }
        }

        var top = Open(root);
        var rootMain = down ? Y(root) : X(root);
        if (layout == "both")
        {
            var middle = X(root) + W(root) / 2;
            PlaceKids(rootMain, W(root), CrossCenter(root), [.. top.Where(k => X(k) + W(k) / 2 >= middle)], 1);
            PlaceKids(rootMain, W(root), CrossCenter(root), [.. top.Where(k => X(k) + W(k) / 2 < middle)], -1);
        }
        else PlaceKids(rootMain, Main(root), CrossCenter(root), top, 1);
        return output;
    }

    public static JsonObject RootOf(JsonObject node, IReadOnlyDictionary<string, JsonObject> items)
    {
        var at = node;
        for (var guard = 0; guard < items.Count && ParentOf(at) is { } up && items.TryGetValue(up, out var next); guard++) at = next;
        return at;
    }

    public static Dictionary<string, List<JsonObject>> ChildrenById(IEnumerable<JsonObject> items) =>
        items.Where(i => ParentOf(i) is not null)
            .GroupBy(i => ParentOf(i)!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

    private static double Center(JsonObject item, string axis) =>
        (Num(item, axis, out var v) ? v : 0) + (Num(item, axis == "x" ? "w" : "h", out var size) ? size : 0) / 2;

    private static bool Num(JsonObject item, string field, out double value) => BoardDocument.IsNumber(item[field], out value);
}
