using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// The board document (format version 1, spec §4): <c>{ "version": 1, "items": [...], "board": {...} }</c>, the
/// optional <c>board</c> holding the board's own settings (<see cref="BoardStyle.CheckBoard"/>). The backend checks only
/// the fields every item has, the shared <c>text</c> slot and a shape's <c>sections</c> (<see cref="BoardText"/>), connectors
/// (<see cref="BoardConnectors"/>), frames, swimlanes and groups (<see cref="BoardContainers"/>), images and pen strokes
/// (<see cref="BoardMedia"/>), icons (<see cref="BoardIcons"/>) and code blocks, grids and flip cards
/// (<see cref="BoardStructured"/>), so items of types it does not know (a newer web, a future plugin) pass untouched.
/// </summary>
public static class BoardDocument
{
    public const int FormatVersion = 1;
    public const int MaxItems = 50_000;
    public const int MaxBytes = 10 * 1024 * 1024;

    /// <summary>A board with nothing on it.</summary>
    public const string Empty = """{"version":1,"items":[]}""";

    private static readonly string[] Numbers = ["x", "y", "rotation", "z"];
    private static readonly string[] Sizes = ["w", "h"];

    /// <summary>Parses and checks a document sent whole (the web's save).</summary>
    public static Result<JsonObject> Parse(string json)
    {
        if (Encoding.UTF8.GetByteCount(json) > MaxBytes)
            return Fail($"it is larger than {MaxBytes / 1024 / 1024} MB");

        JsonNode? node;
        try { node = JsonNode.Parse(json); }
        catch (JsonException) { return Fail("it is not valid JSON"); }

        if (node is not JsonObject document) return Fail("it is not a JSON object");
        var problem = Check(document);
        return problem is null ? Result<JsonObject>.Success(document) : Result<JsonObject>.Failure([problem]);
    }

    /// <summary>The first problem of the document, or null when every item has its common fields right.</summary>
    public static Error? Check(JsonObject document)
    {
        if (!IsNumber(document["version"], out var version) || version != FormatVersion)
            return BoardErrors.InvalidDocument($"version must be {FormatVersion}");
        if (document["items"] is not JsonArray items) return BoardErrors.InvalidDocument("items must be an array");
        if (items.Count > MaxItems) return BoardErrors.InvalidDocument($"it has more than {MaxItems} items");
        if (BoardStyle.CheckBoard(document["board"]) is { } boardProblem) return BoardErrors.InvalidDocument(boardProblem);

        var types = new Dictionary<string, string>(StringComparer.Ordinal);
        var byId = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        var connectors = new List<(int Index, JsonObject Item)>();
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is not JsonObject item) return BoardErrors.InvalidDocument($"items[{i}] must be an object");
            var id = AsString(item["id"]);
            if (string.IsNullOrEmpty(id)) return BoardErrors.InvalidDocument($"items[{i}].id must be a non-empty string");
            if (types.ContainsKey(id)) return BoardErrors.InvalidDocument($"items[{i}].id {id} is repeated");
            var type = AsString(item["type"]);
            if (string.IsNullOrEmpty(type)) return BoardErrors.InvalidDocument($"items[{i}].type must be a non-empty string");
            types[id] = type;
            byId[id] = item;
            if (BoardStyle.Check(item) is { } styleProblem) return BoardErrors.InvalidDocument($"items[{i}] {styleProblem}");
            if (BoardLinks.Check(item) is { } linkProblem) return BoardErrors.InvalidDocument($"items[{i}] {linkProblem}");
            // A connector and a group have no place of their own: their ends or members say where they go.
            if (type is BoardConnectors.Type or BoardContainers.Group)
            {
                if (!IsNumber(item["z"], out _)) return BoardErrors.InvalidDocument($"items[{i}].z must be a number");
                if (type == BoardConnectors.Type) connectors.Add((i, item));
                continue;
            }

            foreach (var field in Numbers)
                if (!IsNumber(item[field], out _)) return BoardErrors.InvalidDocument($"items[{i}].{field} must be a number");
            foreach (var field in Sizes)
                if (!IsNumber(item[field], out var size) || size <= 0)
                    return BoardErrors.InvalidDocument($"items[{i}].{field} must be positive");
            if (item["text"] is { } text && BoardText.Check(text) is { } problem)
                return BoardErrors.InvalidDocument($"items[{i}].text: {problem}");
            if (item["sections"] is { } sections && BoardText.CheckSections(sections) is { } sectionsProblem)
                return BoardErrors.InvalidDocument($"items[{i}].sections: {sectionsProblem}");
            if (type == BoardContainers.Frame && BoardContainers.CheckFrame(item) is { } frameProblem)
                return BoardErrors.InvalidDocument($"items[{i}] (frame {id}) {frameProblem}");
            if (type == BoardContainers.Swimlane && BoardContainers.CheckSwimlane(item) is { } poolProblem)
                return BoardErrors.InvalidDocument($"items[{i}] (swimlane {id}) {poolProblem}");
            if (type == BoardMedia.Image && BoardMedia.CheckImage(item) is { } imageProblem)
                return BoardErrors.InvalidDocument($"items[{i}] (image {id}) {imageProblem}");
            if (type == BoardMedia.Pen && BoardMedia.CheckPen(item) is { } penProblem)
                return BoardErrors.InvalidDocument($"items[{i}] (pen {id}) {penProblem}");
            if (type == BoardIcons.Type && BoardIcons.Check(item) is { } iconProblem)
                return BoardErrors.InvalidDocument($"items[{i}] (icon {id}) {iconProblem}");
            if (BoardStructured.Check(item) is { } structuredProblem)
                return BoardErrors.InvalidDocument($"items[{i}] ({type} {id}) {structuredProblem}");
        }

        foreach (var (i, connector) in connectors)
            if (BoardConnectors.Check(connector, types) is { } problem)
                return BoardErrors.InvalidDocument($"items[{i}] (connector {AsString(connector["id"])}) {problem}");

        if (BoardContainers.CheckParents(byId) is { } parentProblem) return BoardErrors.InvalidDocument(parentProblem);
        if (BoardTrees.Check(byId) is { } treeProblem) return BoardErrors.InvalidDocument(treeProblem);

        return Encoding.UTF8.GetByteCount(Serialize(document)) > MaxBytes
            ? BoardErrors.InvalidDocument($"it is larger than {MaxBytes / 1024 / 1024} MB")
            : null;
    }

    public static JsonArray Items(JsonObject document) => (JsonArray)document["items"]!;

    public static int ItemCount(JsonObject document) => Items(document).Count;

    public static string Serialize(JsonObject document) => document.ToJsonString();

    public static string? AsString(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    public static bool IsNumber(JsonNode? node, out double number)
    {
        number = 0;
        if (node is not JsonValue value || value.GetValueKind() != JsonValueKind.Number) return false;
        // A parsed number and one set in memory (an int, a double) read alike through their JSON text.
        number = double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture);
        return double.IsFinite(number);
    }

    private static Result<JsonObject> Fail(string problem) => Result<JsonObject>.Failure([BoardErrors.InvalidDocument(problem)]);
}
