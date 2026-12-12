using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>The item types a board knows, by name. An item of any other type is refused.</summary>
public sealed class BoardItemTypes
{
    private readonly Dictionary<string, IBoardItemType> _byName;

    public BoardItemTypes(IEnumerable<IBoardItemType> types) =>
        _byName = types.ToDictionary(t => t.Name, StringComparer.Ordinal);

    /// <summary>The types that ship with the module.</summary>
    public static IReadOnlyList<IBoardItemType> BuiltIn { get; } =
        [new StickyType(), new ShapeType(), new TextType(), new ConnectorType(), new FrameType(), new GroupType(),
         new IconType(), new ImageType(), new PenType(), new CodeType(), new CardType(), new GridType(), new SwimlaneType(),
         new DbTableType(), new SequenceType(), new ChartType(), new RecordsType(), new DocType(), new SlideType(), new JourneyType(), new StoryMapType()];

    public IBoardItemType? Find(string? name) => name is null ? null : _byName.GetValueOrDefault(name);

    public IReadOnlyCollection<string> Names => _byName.Keys;
}
