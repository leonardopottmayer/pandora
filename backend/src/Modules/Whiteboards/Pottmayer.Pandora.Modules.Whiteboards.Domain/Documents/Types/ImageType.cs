namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>An uploaded image (<c>image</c> is its id) drawn to its box; <c>name</c> is the file it came from.</summary>
public sealed class ImageType : IBoardItemType
{
    public const int MaxNameLength = 200;

    private static readonly string[] Keys = ["image", "name"];

    public string Name => "image";
    public bool HasBox => true;
    public bool HoldsItems => false;

    // ponytail: the id is not looked up; an image the user cannot read draws as a broken one.
    public string? Check(BoardItem item, BoardCheck board)
    {
        if (Json.UnknownKey(item.Data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (!Guid.TryParse(Json.AsString(item.Data["image"]), out _)) return "data.image must be an image id";
        if (item.Data["name"] is { } name && (Json.AsString(name) is not { } text || text.Length > MaxNameLength))
            return $"data.name must be a string of at most {MaxNameLength} characters";
        return null;
    }
}
