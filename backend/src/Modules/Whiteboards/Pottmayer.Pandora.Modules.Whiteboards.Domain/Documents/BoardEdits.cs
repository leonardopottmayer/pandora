using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// Item-level changes to a board document, in the document's own format (what agents send). Each one changes the
/// document in place; the caller checks the whole document after (<see cref="BoardDocument.Check"/>) before saving.
/// Where rich text goes (<c>data.text</c>, <c>data.label</c>) a plain string is taken too, a paragraph per line.
/// </summary>
public static class BoardEdits
{
    private static readonly string[] TextKeys = ["text", "label"];

    /// <summary>
    /// Adds items on top of the board. <c>id</c> is generated when left out, <c>z</c> stacks them above everything,
    /// <c>rotation</c> is 0 and <c>data</c> empty by default. Returns the ids in the order sent.
    /// </summary>
    public static Result<string[]> Add(JsonObject document, JsonArray items)
    {
        var list = Items(document);
        var ids = new HashSet<string>(list.Select(i => Json.AsString(i?["id"])).OfType<string>(), StringComparer.Ordinal);
        var z = list.Select(i => Json.IsNumber(i?["z"], out var value) ? value : 0).DefaultIfEmpty(0).Max();
        var added = new List<string>();

        foreach (var node in items)
        {
            if (node?.DeepClone() is not JsonObject item) return Fail($"items[{added.Count}] must be an object");
            if (item["id"] is null) item["id"] = NewId();
            var id = Json.AsString(item["id"]);
            if (string.IsNullOrEmpty(id)) return Fail($"items[{added.Count}].id must be a non-empty string");
            if (!ids.Add(id)) return Fail($"the id {id} is already on the board");

            item["z"] ??= ++z;
            if (item["x"] is not null) item["rotation"] ??= 0;
            item["data"] ??= new JsonObject();
            if (item["data"] is JsonObject data) PlainToRich(data);
            list.Add(item);
            added.Add(id);
        }

        return Result<string[]>.Success([.. added]);
    }

    /// <summary>
    /// Changes items by <c>id</c>. A field sent replaces the item's (null removes it, as <c>parent: null</c>);
    /// <c>data</c> and its <c>style</c> are merged key by key the same way. <c>type</c> cannot change.
    /// </summary>
    public static Result<string[]> Update(JsonObject document, JsonArray changes)
    {
        var byId = ById(document);
        var changed = new List<string>();
        // The columns each changed database table had, to see which an update removed.
        var columnsBefore = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var node in changes)
        {
            if (node is not JsonObject change) return Fail($"changes[{changed.Count}] must be an object");
            var id = Json.AsString(change["id"]);
            if (id is null || !byId.TryGetValue(id, out var item)) return Fail($"changes[{changed.Count}]: no item {id} on the board");
            if (change["type"] is { } type && Json.AsString(type) != Json.AsString(item["type"]))
                return Fail($"item {id}: type cannot change; delete it and add another");

            if (item["data"] is JsonObject before && Json.AsString(item["type"]) == "dbtable")
                columnsBefore.TryAdd(id, Types.DbTableType.ColumnIds(before));

            foreach (var (key, value) in change)
            {
                if (key is "id" or "type") continue;
                if (key == "data" && value is JsonObject data && item["data"] is JsonObject current)
                {
                    PlainToRich(data);
                    Merge(current, data);
                }
                else Set(item, key, value);
            }

            changed.Add(id);
        }

        var removedColumns = columnsBefore.ToDictionary(
            t => t.Key, t => t.Value.Except(Types.DbTableType.ColumnIds((JsonObject)byId[t.Key]["data"]!)).ToHashSet(), StringComparer.Ordinal);
        DropReferencesTo(document, removedColumns);
        return Result<string[]>.Success([.. changed]);
    }

    /// <summary>
    /// Columns an update removed from database tables: the references lose the pairs that named them, and a reference
    /// left with none goes away with its connector.
    /// </summary>
    private static void DropReferencesTo(JsonObject document, Dictionary<string, HashSet<string>> removed)
    {
        if (removed.Values.All(r => r.Count == 0)) return;
        bool Gone(JsonNode? end, JsonNode? column) =>
            removed.TryGetValue(Json.AsString(end?["item"]) ?? string.Empty, out var columns) && columns.Contains(Json.AsString(column) ?? string.Empty);
        var list = Items(document);
        for (var i = list.Count - 1; i >= 0; i--)
        {
            if (list[i]?["data"] is not JsonObject data || data["reference"]?["columns"] is not JsonArray pairs) continue;
            for (var p = pairs.Count - 1; p >= 0; p--)
                if (Gone(data["from"], pairs[p]?["from"]) || Gone(data["to"], pairs[p]?["to"])) pairs.RemoveAt(p);
            if (pairs.Count == 0) list.RemoveAt(i);
        }
    }

    /// <summary>
    /// Removes items by id, with what the removed frames and groups hold, a removed tree node's branch, the connectors
    /// attached to anything removed, and groups left with no member. Returns every id removed.
    /// </summary>
    public static Result<string[]> Delete(JsonObject document, IReadOnlyList<string> ids)
    {
        var list = Items(document);
        var byId = ById(document);
        if (ids.FirstOrDefault(id => !byId.ContainsKey(id)) is { } missing) return Fail($"no item {missing} on the board");

        var removed = new HashSet<string>(ids, StringComparer.Ordinal);
        // Each pass may free more: a frame's members, then connectors to them, then a group they emptied.
        for (var grew = true; grew;)
        {
            grew = false;
            foreach (var (id, item) in byId)
            {
                if (removed.Contains(id)) continue;
                var gone =
                    (Json.AsString(item["parent"]) is { } parent && removed.Contains(parent))
                    || (Json.AsString(item["tree"]?["parent"]) is { } treeParent && removed.Contains(treeParent))
                    || EndsAt(item, "from", removed) || EndsAt(item, "to", removed)
                    || (Json.AsString(item["type"]) == "group"
                        && !byId.Values.Any(m => Json.AsString(m["parent"]) == id && !removed.Contains(Json.AsString(m["id"])!)));
                if (gone) grew = removed.Add(id) || grew;
            }
        }

        for (var i = list.Count - 1; i >= 0; i--)
            if (removed.Contains(Json.AsString(list[i]?["id"]) ?? string.Empty)) list.RemoveAt(i);
        return Result<string[]>.Success([.. removed]);
    }

    private static bool EndsAt(JsonObject item, string side, HashSet<string> removed) =>
        Json.AsString(item["data"]?[side]?["item"]) is { } target && removed.Contains(target);

    private static void Merge(JsonObject current, JsonObject change)
    {
        foreach (var (key, value) in change)
        {
            if (key == "style" && value is JsonObject style)
            {
                var merged = current["style"] as JsonObject ?? [];
                foreach (var (styleKey, styleValue) in style) Set(merged, styleKey, styleValue);
                current["style"] = merged;
            }
            else Set(current, key, value);
        }
    }

    private static void Set(JsonObject target, string key, JsonNode? value)
    {
        if (value is null) target.Remove(key);
        else target[key] = value.DeepClone();
    }

    private static void PlainToRich(JsonObject data)
    {
        foreach (var key in TextKeys)
            if (data[key] is JsonValue value && Json.AsString(value) is { } plain)
                data[key] = RichText.FromPlain(plain);
    }

    private static JsonArray Items(JsonObject document) => (JsonArray)document["items"]!;

    private static Dictionary<string, JsonObject> ById(JsonObject document) =>
        Items(document).OfType<JsonObject>().Where(i => Json.AsString(i["id"]) is not null)
            .ToDictionary(i => Json.AsString(i["id"])!, StringComparer.Ordinal);

    private static string NewId() => Guid.NewGuid().ToString("N")[..12];

    private static Result<string[]> Fail(string problem) => Result<string[]>.Failure([BoardErrors.InvalidEdit(problem)]);
}
