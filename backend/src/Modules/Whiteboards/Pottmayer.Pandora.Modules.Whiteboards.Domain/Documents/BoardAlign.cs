using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// Lines items up or spaces them evenly (spec Q4), by their bounding boxes (a rotated item by the box around it, a
/// group by its members'). Moving a frame or a group moves what it holds.
/// </summary>
public static class BoardAlign
{
    public static readonly IReadOnlyList<string> Ways =
        ["left", "center", "right", "top", "middle", "bottom", "distribute-horizontally", "distribute-vertically"];

    private readonly record struct Box(double X, double Y, double W, double H)
    {
        public double Right => X + W;
        public double Bottom => Y + H;
    }

    public static Error? Align(JsonObject document, IReadOnlyList<string> ids, string how)
    {
        if (!Ways.Contains(how)) return BoardErrors.InvalidItem($"how must be one of {string.Join(", ", Ways)}");
        var distribute = how.StartsWith("distribute", StringComparison.Ordinal);
        if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Count) return BoardErrors.InvalidItem("an item is named twice");
        if (ids.Count < (distribute ? 3 : 2))
            return BoardErrors.InvalidItem(distribute ? "distributing needs at least three items" : "aligning needs at least two items");

        var byId = BoardDocument.Items(document).OfType<JsonObject>()
            .ToDictionary(i => BoardDocument.AsString(i["id"]) ?? string.Empty, StringComparer.Ordinal);
        foreach (var id in ids)
        {
            if (!byId.TryGetValue(id, out var item)) return BoardErrors.ItemNotFound(id);
            if (BoardConnectors.IsConnector(item)) return BoardErrors.InvalidItem($"{id} is a connector: it follows its ends");
        }

        var inside = BoardContainers.Descendants(byId, ids);
        if (ids.FirstOrDefault(inside.Contains) is { } nested)
            return BoardErrors.InvalidItem($"{nested} is inside another item of the list; align the outer one");

        var boxes = new Dictionary<string, Box>(StringComparer.Ordinal);
        foreach (var id in ids)
        {
            if (BoxOf(id, byId) is not { } box) return BoardErrors.InvalidItem($"{id} has no position to align");
            boxes[id] = box;
        }

        var all = new Box(boxes.Values.Min(b => b.X), boxes.Values.Min(b => b.Y), 0, 0);
        all = all with { W = boxes.Values.Max(b => b.Right) - all.X, H = boxes.Values.Max(b => b.Bottom) - all.Y };
        var moves = distribute ? Distribute(boxes, all, how == "distribute-horizontally") : Line(boxes, all, how);
        foreach (var (id, (dx, dy)) in moves) Move(id, dx, dy, byId);
        return null;
    }

    private static Dictionary<string, (double, double)> Line(Dictionary<string, Box> boxes, Box all, string how) =>
        boxes.ToDictionary(p => p.Key, p =>
        {
            var b = p.Value;
            return how switch
            {
                "left" => (all.X - b.X, 0d),
                "center" => (all.X + all.W / 2 - (b.X + b.W / 2), 0d),
                "right" => (all.Right - b.Right, 0d),
                "top" => (0d, all.Y - b.Y),
                "middle" => (0d, all.Y + all.H / 2 - (b.Y + b.H / 2)),
                _ => (0d, all.Bottom - b.Bottom),
            };
        }, StringComparer.Ordinal);

    /// <summary>Equal gaps between neighbours, keeping the first and last where they are.</summary>
    private static Dictionary<string, (double, double)> Distribute(Dictionary<string, Box> boxes, Box all, bool across)
    {
        var order = boxes.OrderBy(p => across ? p.Value.X : p.Value.Y).ToList();
        var used = order.Sum(p => across ? p.Value.W : p.Value.H);
        var gap = ((across ? all.W : all.H) - used) / (order.Count - 1);
        var at = across ? all.X : all.Y;
        var moves = new Dictionary<string, (double, double)>(StringComparer.Ordinal);
        foreach (var (id, b) in order)
        {
            moves[id] = across ? (at - b.X, 0d) : (0d, at - b.Y);
            at += (across ? b.W : b.H) + gap;
        }

        return moves;
    }

    /// <summary>The box around an item: its own (turned, if rotated), or its members' for a group.</summary>
    private static Box? BoxOf(string id, IReadOnlyDictionary<string, JsonObject> byId)
    {
        var item = byId[id];
        if (BoardContainers.IsGroup(item))
        {
            var members = BoardContainers.Descendants(byId, [id]).Select(m => OwnBox(byId[m])).OfType<Box>().ToList();
            if (members.Count == 0) return null;
            var x = members.Min(b => b.X);
            var y = members.Min(b => b.Y);
            return new Box(x, y, members.Max(b => b.Right) - x, members.Max(b => b.Bottom) - y);
        }

        return OwnBox(item);
    }

    private static Box? OwnBox(JsonObject item)
    {
        if (!BoardDocument.IsNumber(item["x"], out var x) || !BoardDocument.IsNumber(item["y"], out var y)
            || !BoardDocument.IsNumber(item["w"], out var w) || !BoardDocument.IsNumber(item["h"], out var h))
            return null;
        var degrees = BoardDocument.IsNumber(item["rotation"], out var r) ? r : 0;
        if (degrees % 360 == 0) return new Box(x, y, w, h);
        // A turned box takes the room of its corners, around its center.
        var a = degrees * Math.PI / 180;
        var bw = Math.Abs(w * Math.Cos(a)) + Math.Abs(h * Math.Sin(a));
        var bh = Math.Abs(w * Math.Sin(a)) + Math.Abs(h * Math.Cos(a));
        return new Box(x + w / 2 - bw / 2, y + h / 2 - bh / 2, bw, bh);
    }

    /// <summary>Moves an item, and what it holds; a connector moves its free ends.</summary>
    private static void Move(string id, double dx, double dy, IReadOnlyDictionary<string, JsonObject> byId)
    {
        if (dx == 0 && dy == 0) return;
        foreach (var member in BoardContainers.Descendants(byId, [id]).Append(id))
            BoardItems.Shift(byId[member], dx, dy);
    }
}
