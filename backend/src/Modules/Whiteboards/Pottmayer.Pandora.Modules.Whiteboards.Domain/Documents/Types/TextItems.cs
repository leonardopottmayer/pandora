using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>The checks the types with a text and a style share.</summary>
internal static class TextItems
{
    /// <summary>The first problem of <paramref name="data"/>: only <paramref name="keys"/>, a rich <c>text</c>, a valid <c>style</c>.</summary>
    public static string? Check(JsonObject data, IReadOnlyList<string> keys, IReadOnlyList<StyleField> style)
    {
        if (Json.UnknownKey(data, keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(keys)}";
        if (data["text"] is { } text && RichText.Check(text) is { } problem) return $"text: {problem}";
        return ItemStyle.Check(data["style"], style);
    }
}
