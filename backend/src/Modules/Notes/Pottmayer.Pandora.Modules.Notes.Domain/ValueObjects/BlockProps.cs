using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Notes.Domain.ValueObjects;

/// <summary>
/// The props each block type the editor knows takes, and the values each accepts: what a page sent to
/// the server is held to, so a wrong prop is refused instead of saved and drawn broken. A type not
/// listed passes as sent (a block of a newer editor); a null prop counts as absent. Keep it in step with
/// <c>client-web/src/modules/notes/lib/blocks.ts</c> and the rich blocks' components, which write the props.
/// </summary>
internal static partial class BlockProps
{
    private sealed record Rule(string Expected, Func<JsonNode, bool> Accepts);

    private static readonly Rule Text = new("a string", IsString);
    private static readonly Rule Flag = new("true or false", node => node.GetValueKind() is JsonValueKind.True or JsonValueKind.False);
    private static readonly Rule Id = new("an id (a GUID)", node => IsString(node) && Guid.TryParse(node.GetValue<string>(), out _));
    private static readonly Rule Inlines = new("a list of inlines (objects)", IsInlines);
    private static readonly Rule Strings = new("a list of strings", node => node is JsonArray items && items.All(item => item is not null && IsString(item)));
    private static readonly Rule Width = new("a positive number", node => node.GetValueKind() == JsonValueKind.Number && node.GetValue<double>() > 0);
    private static readonly Rule Color = OneOf("gray", "orange", "yellow", "green", "blue", "purple", "magenta", "red");
    private static readonly Rule Align = OneOf("left", "center", "right");

    private static readonly (string, Rule)[] Style = [("color", Color), ("background", Color), ("align", Align)];

    private static readonly Dictionary<string, Dictionary<string, Rule>> Types = new()
    {
        ["paragraph"] = Props(Style),
        ["heading"] = Props([("level", Numbers(1, 2, 3)), ("toggle", Flag), ("open", Flag), .. Style]),
        ["bulleted"] = Props(Style),
        ["numbered"] = Props(Style),
        ["todo"] = Props([("checked", Flag), .. Style]),
        ["quote"] = Props(Style),
        ["code"] = Props([("language", Text), .. Style]),
        ["callout"] = Props([("tone", OneOf("note", "info", "success", "warning", "error")), ("title", Text), ("fold", OneOf("+", "-")), .. Style]),
        ["toggle"] = Props([("open", Flag), .. Style]),
        ["divider"] = Props(),
        ["columns"] = Props(),
        ["column"] = Props(),
        ["synced"] = Props(),
        ["breadcrumb"] = Props(),
        ["subpages"] = Props(),
        ["tags"] = Props(("tags", Strings)),
        ["tag-pages"] = Props(("tags", Strings)),
        ["template-button"] = Props(("label", Text)),
        ["decision"] = Props(("status", OneOf("open", "decided", "rejected"))),
        ["page-link"] = Props(("pageId", Id), ("look", OneOf("card", "preview"))),
        ["synced-ref"] = Props(("pageId", Id), ("blockId", Text)),
        ["table"] = Props(("header", Flag), ("rows", new Rule("rows of cells, each cell a list of inlines",
            node => node is JsonArray rows && rows.All(row => row is JsonArray cells && cells.All(cell => cell is not null && IsInlines(cell)))))),
        ["properties"] = Props(("rows", new Rule("a list of { \"key\": [inlines], \"value\": [inlines] }",
            node => node is JsonArray rows && rows.All(row => row is JsonObject fields
                && fields.All(field => field.Key is "key" or "value" && (field.Value is null || IsInlines(field.Value))))))),
        ["image"] = Props(("mediaId", Id), ("src", Text), ("width", Width), ("align", Align)),
        ["file"] = Props(("mediaId", Id), ("name", Text)),
        ["audio"] = Props(("mediaId", Id), ("name", Text), ("url", Text)),
        ["pdf"] = Props(("mediaId", Id), ("name", Text), ("url", Text)),
        ["gallery"] = Props(("items", new Rule("a list of { \"mediaId\": \"<id>\", \"caption\": \"...\" }",
            node => node is JsonArray items && items.All(item => item is JsonObject fields && fields.All(field =>
                field.Value is null || field.Key switch { "mediaId" => Id.Accepts(field.Value), "caption" => IsString(field.Value), _ => false }))))),
        ["bookmark"] = Props(("url", Text), ("title", Text), ("description", Text), ("siteName", Text), ("imageUrl", Text), ("iconUrl", Text)),
        ["embed"] = Props(("url", Text)),
        ["video"] = Props(("url", Text)),
        ["mermaid"] = Props(("code", Text)),
        ["math"] = Props(("latex", Text)),
        ["ai"] = Props(("prompt", Text), ("output", Inlines), ("generatedAt", Text)),
        ["agenda-list"] = Props(("mode", OneOf("today", "tasks", "events")), ("listId", Id), ("days", Numbers(7, 30)), ("calendarId", Id)),
        ["finance-summary"] = Props(("mode", OneOf("account", "card", "expenses")), ("accountId", Id), ("cardId", Id),
            ("month", new Rule("a month, yyyy-MM", node => IsString(node) && MonthRegex().IsMatch(node.GetValue<string>())))),
    };

    /// <summary>The first prop a known block type does not take, or whose value it does not accept; null when all are right.</summary>
    public static string? Check(JsonArray blocks)
    {
        foreach (var block in blocks.OfType<JsonObject>())
        {
            var id = (string)block["id"]!;
            var type = (string)block["type"]!;
            if (Types.TryGetValue(type, out var rules) && block["props"] is JsonObject props)
                foreach (var (name, value) in props)
                {
                    if (!rules.TryGetValue(name, out var rule))
                        return rules.Count == 0
                            ? $"The block \"{id}\" ({type}) takes no props, but has \"{name}\"."
                            : $"The block \"{id}\" ({type}) takes no prop \"{name}\"; its props are: {string.Join(", ", rules.Keys)}.";
                    if (value is not null && !rule.Accepts(value))
                        return $"The prop \"{name}\" of block \"{id}\" ({type}) must be {rule.Expected}.";
                }

            if (block["children"] is JsonArray children && Check(children) is { } problem)
                return problem;
        }
        return null;
    }

    private static Dictionary<string, Rule> Props(params (string Name, Rule Rule)[] props) =>
        props.ToDictionary(prop => prop.Name, prop => prop.Rule);

    private static Rule OneOf(params string[] values) =>
        new($"one of: {string.Join(", ", values)}", node => IsString(node) && values.Contains(node.GetValue<string>()));

    private static Rule Numbers(params int[] values) =>
        new($"one of: {string.Join(", ", values)}", node => node.GetValueKind() == JsonValueKind.Number && values.Any(value => node.GetValue<double>() == value));

    private static bool IsString(JsonNode node) => node.GetValueKind() == JsonValueKind.String;

    private static bool IsInlines(JsonNode node) => node is JsonArray items && items.All(item => item is JsonObject);

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex MonthRegex();
}
