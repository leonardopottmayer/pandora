using System.Text.Json;
using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// Links and layers (W5). An item's <c>link</c> is a URL (<c>https</c>, <c>http</c>, <c>mailto</c>) or
/// <c>item:{id}</c>, another item of the board (D2); its <c>layer</c> names one of <c>board.layers</c>, none or an
/// unknown one meaning the base layer (D3). A layer is a named set that hides and locks together, not a stacking level.
/// </summary>
public static class BoardLinks
{
    public const string ItemPrefix = "item:";
    public const string BaseLayer = "base";
    public const int MaxLayers = 50;
    public const int MaxLayerName = 60;
    public const int MaxLinkLength = 2048;

    private static readonly string[] Schemes = ["https://", "http://", "mailto:"];

    /// <summary>The first problem of an item's link and layer as stored (a whole save: the target may be gone), or null.</summary>
    public static string? Check(JsonObject item)
    {
        if (item["link"] is { } link && CheckLink(BoardDocument.AsString(link)) is { } problem) return problem;
        if (item["layer"] is { } layer && string.IsNullOrEmpty(BoardDocument.AsString(layer)))
            return "layer must be a non-empty string";
        return null;
    }

    private static string? CheckLink(string? link)
    {
        if (string.IsNullOrEmpty(link) || link.Length > MaxLinkLength)
            return $"link must be a non-empty string of at most {MaxLinkLength} characters";
        if (link.StartsWith(ItemPrefix, StringComparison.Ordinal))
            return link.Length > ItemPrefix.Length ? null : "link item: must name an item";
        return Schemes.Any(s => link.StartsWith(s, StringComparison.OrdinalIgnoreCase)) && link.Length > 7
            ? null
            : "link must start with https://, http://, mailto: or item:";
    }

    /// <summary>
    /// Sets an item's link and layer (an agent's add or update): an empty string removes either; an <c>item:</c> link
    /// must name an item of the board and the layer one of <c>board.layers</c>.
    /// </summary>
    public static string? Set(JsonObject document, JsonObject item, string? link, string? layer, IReadOnlyCollection<string> ids)
    {
        var id = BoardDocument.AsString(item["id"]);
        if ((link ?? layer) is not null && BoardContainers.IsGroup(item)) return $"{id} is a group: link or layer its members";
        if (link is { Length: 0 }) item.Remove("link");
        else if (link is not null)
        {
            if (BoardConnectors.IsConnector(item)) return $"{id} is a connector: links are for items with a box";
            if (CheckLink(link) is { } problem) return $"{id}: {problem}";
            if (link.StartsWith(ItemPrefix, StringComparison.Ordinal) && !ids.Contains(link[ItemPrefix.Length..]))
                return $"{id}: link names item {link[ItemPrefix.Length..]}, which is not on the board";
            item["link"] = link;
        }

        if (layer is { Length: 0 } or BaseLayer) item.Remove("layer");
        else if (layer is not null)
        {
            if (!LayerIds(document).Contains(layer)) return $"{id}: layer {layer} is not one of the board's layers";
            item["layer"] = layer;
        }

        return null;
    }

    /// <summary>The ids in <c>board.layers</c>.</summary>
    public static HashSet<string> LayerIds(JsonObject document) =>
        document["board"]?["layers"] is JsonArray layers
            ? layers.Select(l => BoardDocument.AsString(l?["id"])).OfType<string>().ToHashSet(StringComparer.Ordinal)
            : [];

    /// <summary>The first problem of <c>board.layers</c>, or null.</summary>
    public static string? CheckLayers(JsonNode? node)
    {
        if (node is null) return null;
        if (node is not JsonArray layers) return "board.layers must be an array";
        if (layers.Count > MaxLayers) return $"board.layers has more than {MaxLayers} layers";
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < layers.Count; i++)
        {
            if (layers[i] is not JsonObject layer) return $"board.layers[{i}] must be an object";
            var id = BoardDocument.AsString(layer["id"]);
            if (string.IsNullOrEmpty(id) || !seen.Add(id)) return $"board.layers[{i}].id must be a non-empty string, used once";
            var name = BoardDocument.AsString(layer["name"]);
            if (id != BaseLayer && (string.IsNullOrWhiteSpace(name) || name.Length > MaxLayerName))
                return $"board.layers[{i}].name must be a non-empty string of at most {MaxLayerName} characters";
            foreach (var flag in new[] { "hidden", "locked" })
                if (layer[flag] is { } value && value.GetValueKind() is not (JsonValueKind.True or JsonValueKind.False))
                    return $"board.layers[{i}].{flag} must be true or false";
        }

        return null;
    }

    /// <summary>
    /// Replaces <c>board.layers</c> (an agent sends the whole list); items on a layer the list drops go to the base layer.
    /// </summary>
    public static string? SetLayers(JsonObject document, IReadOnlyList<BoardLayer> layers)
    {
        var node = new JsonArray();
        foreach (var layer in layers)
        {
            var entry = new JsonObject { ["id"] = layer.Id };
            if (layer.Id != BaseLayer) entry["name"] = layer.Name;
            if (layer.Hidden == true) entry["hidden"] = true;
            if (layer.Locked == true) entry["locked"] = true;
            node.Add(entry);
        }

        if (CheckLayers(node) is { } problem) return problem;
        if (document["board"] is not JsonObject settings) document["board"] = settings = new JsonObject();
        if (node.Count == 0) settings.Remove("layers");
        else settings["layers"] = node;

        var kept = LayerIds(document);
        foreach (var item in BoardDocument.Items(document).OfType<JsonObject>())
            if (BoardDocument.AsString(item["layer"]) is { } layer && !kept.Contains(layer)) item.Remove("layer");
        return null;
    }
}

/// <summary>A board layer (W5 D3): its id, its name (none for the base layer), and whether it is hidden and locked.</summary>
public sealed record BoardLayer(string Id, string? Name = null, bool? Hidden = null, bool? Locked = null);
