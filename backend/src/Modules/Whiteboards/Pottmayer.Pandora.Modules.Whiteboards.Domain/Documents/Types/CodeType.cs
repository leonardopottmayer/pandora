namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A code block: plain <c>code</c> drawn in a monospace font with the colors of its <c>language</c>; its height follows
/// its lines.
/// </summary>
public sealed class CodeType : IBoardItemType
{
    public const int MaxCodeLength = 20_000;

    /// <summary>The languages a block can be colored as; <c>plaintext</c> is never colored.</summary>
    public static readonly IReadOnlyList<string> Languages =
    [
        "plaintext", "bash", "c", "cpp", "csharp", "css", "dockerfile", "go", "html", "java", "javascript", "json",
        "kotlin", "markdown", "php", "python", "ruby", "rust", "sql", "swift", "typescript", "yaml",
    ];

    private static readonly string[] Keys = ["code", "language", "style"];
    private static readonly StyleField[] Style = [ItemStyle.LineNumbers, ItemStyle.CodeTheme];

    public string Name => "code";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        if (Json.UnknownKey(item.Data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (item.Data["code"] is { } code && (Json.AsString(code) is not { } text || text.Length > MaxCodeLength))
            return $"data.code must be a string of at most {MaxCodeLength} characters";
        if (!Json.AbsentOrOneOf(item.Data["language"], Languages)) return $"data.language must be {Json.List(Languages)}";
        return ItemStyle.Check(item.Data["style"], Style);
    }
}
