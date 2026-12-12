using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

/// <summary>Puts imported items on a board: fresh ids (so they cannot clash with the board's) and moved by an offset.</summary>
public static class ImportPlacement
{
    public static JsonArray Place(JsonArray items, double dx, double dy)
    {
        var ids = items.OfType<JsonObject>().Select(i => Json.AsString(i["id"])).OfType<string>()
            .ToDictionary(id => id, _ => Guid.NewGuid().ToString("N")[..12], StringComparer.Ordinal);
        var placed = new JsonArray();
        foreach (var item in items.OfType<JsonObject>().Select(i => (JsonObject)i.DeepClone()))
        {
            item["id"] = ids[Json.AsString(item["id"])!];
            if (Json.AsString(item["parent"]) is { } parent && ids.TryGetValue(parent, out var p)) item["parent"] = p;
            if (Json.IsNumber(item["x"], out var x)) item["x"] = x + dx;
            if (Json.IsNumber(item["y"], out var y)) item["y"] = y + dy;
            if (item["data"] is JsonObject data && Json.AsString(item["type"]) == "connector")
            {
                foreach (var end in new[] { "from", "to" })
                {
                    if (data[end] is not JsonObject e) continue;
                    if (Json.AsString(e["item"]) is { } target && ids.TryGetValue(target, out var t)) e["item"] = t;
                    if (Json.IsNumber(e["x"], out var ex)) e["x"] = ex + dx;
                    if (Json.IsNumber(e["y"], out var ey)) e["y"] = ey + dy;
                }

                if (data["waypoints"] is JsonArray points)
                    data["waypoints"] = new JsonArray([.. points.Select((v, i) => (JsonNode?)((Json.IsNumber(v, out var n) ? n : 0) + (i % 2 == 0 ? dx : dy)))]);
            }

            placed.Add(item);
        }

        return placed;
    }

    /// <summary>Where an import goes when no place is given: 200 right of what the board holds, level with its top.</summary>
    public static (double X, double Y) RightOf(JsonObject document)
    {
        var boxes = (document["items"] as JsonArray ?? []).OfType<JsonObject>()
            .Where(i => Json.IsNumber(i["x"], out _) && Json.IsNumber(i["w"], out _))
            .Select(i => (X: (double)i["x"]!, Y: (double)i["y"]!, W: (double)i["w"]!))
            .ToList();
        return boxes.Count == 0 ? (0, 0) : (boxes.Max(b => b.X + b.W) + 200, boxes.Min(b => b.Y));
    }
}
