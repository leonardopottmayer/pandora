using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Services;

/// <summary>
/// The templates every user has (spec Q6 D2): JSON files shipped in this assembly (<c>Templates/*.json</c>), each a
/// name in English and Portuguese and its items in either language, written as <c>whiteboards_add_items</c> takes them.
/// A board made from one gets a fresh copy, with new ids.
/// </summary>
public static class BuiltInTemplates
{
    private sealed record Template(Dictionary<string, string> Name, Dictionary<string, NewBoardItem[]> Items);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly Lazy<IReadOnlyDictionary<string, Template>> All = new(() =>
    {
        var assembly = typeof(BuiltInTemplates).Assembly;
        const string prefix = "Pottmayer.Pandora.Modules.Whiteboards.Application.Templates.";
        return assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(prefix, StringComparison.Ordinal))
            .ToDictionary(
                n => n[prefix.Length..^".json".Length],
                n =>
                {
                    using var stream = assembly.GetManifestResourceStream(n)!;
                    return JsonSerializer.Deserialize<Template>(stream, Json)!;
                });
    });

    /// <summary>The ids, in a stable order.</summary>
    public static IReadOnlyList<string> Ids => [.. All.Value.Keys.Order(StringComparer.Ordinal)];

    public static bool Exists(string id) => All.Value.ContainsKey(id);

    /// <summary>The template's name in the current UI language (English unless it is Portuguese).</summary>
    public static string Name(string id) => All.Value[id].Name[Language()];

    /// <summary>A new document from the template, in the current UI language.</summary>
    public static JsonObject Document(string id)
    {
        var document = BoardDocument.Parse(BoardDocument.Empty).Value!;
        var added = BoardItems.Add(document, All.Value[id].Items[Language()]);
        if (added.IsFailure) throw new InvalidOperationException($"Built-in template {id}: {added.Errors[0].Message}");
        return document;
    }

    private static string Language() =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt" ? "pt-BR" : "en";
}
