using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// An item to add: a sticky note, a shape, a connector, a frame, a group, an image (<paramref name="Image"/>, the id of
/// an uploaded image) or a pen stroke (<paramref name="Points"/>, see <see cref="BoardMedia"/>). Text (and a connector's label) is a plain
/// string or rich-text blocks (<see cref="BoardText"/>). <paramref name="Key"/> names the item within one add call, so a
/// connector's end or another item's <paramref name="Parent"/> of the same call can name it before it has an id.
/// <paramref name="Members"/> puts items already on the board into a new group. <paramref name="Sections"/> are a
/// shape's texts besides its main one (Q7 D1); <paramref name="Lanes"/> and <paramref name="Direction"/> make a
/// swimlane (Q7 D2). <paramref name="TreeParent"/> (an id or a key of the call) adds a tree node (W3): its place comes
/// from the layout, its shape, size and style from its parent when not given. <paramref name="Icon"/> names an icon item's
/// icon (W4, <see cref="BoardIcons"/>). <paramref name="Link"/> and <paramref name="Layer"/> are W5's (<see cref="BoardLinks"/>);
/// an <c>item:</c> link may name a key of the call. A code block, a grid and a flip card take W6's fields
/// (<see cref="BoardStructured"/>).
/// </summary>
public sealed record NewBoardItem(
    string Type, string? Shape = null, double? X = null, double? Y = null, double? W = null, double? H = null,
    JsonNode? Text = null, string? Fill = null, string? Stroke = null, string? Align = null, string? Key = null,
    ConnectorEnd? From = null, ConnectorEnd? To = null, string? Routing = null, JsonNode? Label = null,
    string? StrokeWidth = null, string? Dash = null, string? StartArrow = null, string? EndArrow = null,
    string? Title = null, string? Parent = null, double? Order = null, IReadOnlyList<string>? Members = null,
    string? Image = null, IReadOnlyList<double>? Points = null, IReadOnlyDictionary<string, JsonNode>? Sections = null,
    IReadOnlyList<SwimlaneLane>? Lanes = null, string? Direction = null, bool? Locked = null, double? FillOpacity = null,
    string? Valign = null, string? Font = null, string? FontSize = null, IReadOnlyList<double>? Waypoints = null,
    string? TreeParent = null, string? TreeLayout = null, bool? Collapsed = null, string? Icon = null,
    string? Link = null, string? Layer = null, string? Code = null, string? Language = null, bool? LineNumbers = null,
    string? CodeTheme = null, JsonNode? Cells = null, IReadOnlyList<double>? Columns = null, bool? Header = null,
    JsonNode? Back = null, bool? Flipped = null, string? BackFill = null);

/// <summary>
/// Fields to change on one item; null leaves a field as it is. <paramref name="Parent"/> moves the item into a frame or
/// group; an empty string takes it out. <paramref name="Sections"/> sets a shape's sections by key (an empty text
/// removes one); <paramref name="Lanes"/> replaces a swimlane's lanes. A connector's <paramref name="Waypoints"/> replace
/// its bends (an empty list removes them); changing its routing removes them unless the same change sets them (W2 D3).
/// <paramref name="TreeParent"/> moves a node under another one (an empty string takes it out of its tree, W3).
/// <paramref name="Icon"/> swaps an icon item's icon; a logo takes the new one's brand color unless the change sets a fill.
/// <paramref name="Link"/> and <paramref name="Layer"/> (W5): an empty string removes either. A code block's, a grid's and a
/// flip card's own fields (W6, <see cref="BoardStructured"/>): <paramref name="Cells"/> replaces a grid's cells whole.
/// </summary>
public sealed record BoardItemChange(
    string Id, double? X = null, double? Y = null, double? W = null, double? H = null, double? Rotation = null,
    JsonNode? Text = null, string? Fill = null, string? Stroke = null, string? Shape = null, string? Align = null,
    ConnectorEnd? From = null, ConnectorEnd? To = null, string? Routing = null, JsonNode? Label = null,
    string? StrokeWidth = null, string? Dash = null, string? StartArrow = null, string? EndArrow = null,
    string? Title = null, string? Parent = null, double? Order = null, IReadOnlyList<double>? Points = null,
    IReadOnlyDictionary<string, JsonNode>? Sections = null, IReadOnlyList<SwimlaneLane>? Lanes = null,
    string? Direction = null, bool? Locked = null, double? FillOpacity = null, string? Valign = null, string? Font = null,
    string? FontSize = null, IReadOnlyList<double>? Waypoints = null, string? TreeParent = null, string? TreeLayout = null,
    bool? Collapsed = null, string? Icon = null, string? Link = null, string? Layer = null, string? Code = null,
    string? Language = null, bool? LineNumbers = null, string? CodeTheme = null, JsonNode? Cells = null,
    IReadOnlyList<double>? Columns = null, bool? Header = null, JsonNode? Back = null, bool? Flipped = null,
    string? BackFill = null);

/// <summary>
/// Item-level edits of a board document, for agents (the web saves whole documents). Each edit touches only the
/// fields it names, so whatever else an item holds, known or not, stays as it was.
/// </summary>
public static partial class BoardItems
{
    public const string Sticky = "sticky";
    public const string Shape = "shape";

    /// <summary>The colors a board names; the web maps each to the theme. A <c>#rrggbb</c> hex is allowed too.</summary>
    public static readonly IReadOnlyList<string> Palette =
        ["white", "gray", "black", "yellow", "orange", "red", "pink", "purple", "blue", "cyan", "green", "lime"];

    /// <summary>How text lines up in its item.</summary>
    public static readonly IReadOnlyList<string> Alignments = ["left", "center", "right"];

    /// <summary>
    /// Adds the items on top of the others and returns their new ids, in the order sent. <paramref name="images"/> are
    /// the user's uploaded images the image items name, by id.
    /// </summary>
    public static Result<IReadOnlyList<string>> Add(
        JsonObject document, IReadOnlyList<NewBoardItem> newItems, IReadOnlyDictionary<string, BoardImageInfo>? images = null)
    {
        var items = BoardDocument.Items(document);
        var z = TopZ(items);
        // Ids first, so a connector can name an item of the same call by its key, wherever it comes in the list.
        var ids = newItems.Select(_ => Guid.CreateVersion7().ToString()).ToList();
        var keys = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < newItems.Count; i++)
        {
            if (newItems[i].Key is not { } key) continue;
            if (string.IsNullOrWhiteSpace(key) || !keys.TryAdd(key, ids[i]))
                return Fail<IReadOnlyList<string>>($"key {key} must be non-empty and used once per call");
        }

        var frames = items.OfType<JsonObject>().Count(BoardContainers.IsFrame);
        var allIds = ById(document).Keys.Concat(ids).ToHashSet(StringComparer.Ordinal);
        for (var i = 0; i < newItems.Count; i++)
        {
            var n = newItems[i];
            if (n.Members is not null && n.Type != BoardContainers.Group)
                return Fail<IReadOnlyList<string>>("members are for groups");
            if (n.Image is not null && n.Type != BoardMedia.Image) return Fail<IReadOnlyList<string>>("image is for images");
            if (n.Icon is not null && n.Type != BoardIcons.Type) return Fail<IReadOnlyList<string>>("icon is for icons");
            if (n.Points is not null && n.Type != BoardMedia.Pen) return Fail<IReadOnlyList<string>>("points are for pen strokes");
            if (n.Sections is not null && n.Type != Shape) return Fail<IReadOnlyList<string>>("sections are for shapes");
            if (n.Waypoints is not null && n.Type != BoardConnectors.Type)
                return Fail<IReadOnlyList<string>>("waypoints are for connectors");
            if ((n.Lanes is not null || n.Direction is not null) && n.Type != BoardContainers.Swimlane)
                return Fail<IReadOnlyList<string>>("lanes and direction are for swimlanes");
            if (BoardStructured.Misplaced(n.Type, n.Code, n.Language, n.LineNumbers, n.CodeTheme, n.Cells, n.Columns, n.Header, n.Back, n.Flipped, n.BackFill) is { } misplaced)
                return Fail<IReadOnlyList<string>>(misplaced);
            JsonObject? treeParent = null;
            if (n.TreeParent is { } treeKey && !ById(document).TryGetValue(keys.GetValueOrDefault(treeKey, treeKey), out treeParent))
                return Result<IReadOnlyList<string>>.Failure([BoardErrors.ItemNotFound(treeKey)]);
            var built = n.Type switch
            {
                BoardConnectors.Type => NewConnector(n, ids[i], ++z, keys),
                BoardContainers.Frame => NewFrame(n, ids[i], ++z, ++frames),
                BoardContainers.Swimlane => NewSwimlane(n, ids[i], ++z),
                BoardContainers.Group => NewGroup(n, ids[i], ++z),
                BoardMedia.Image => NewImage(n, ids[i], ++z, images),
                BoardMedia.Pen => NewPen(n, ids[i], ++z),
                BoardIcons.Type => NewIcon(n, ids[i], ++z),
                BoardStructured.Code or BoardStructured.Grid or BoardStructured.Card => BoardStructured.New(n, ids[i], ++z),
                _ => NewBox(treeParent is null ? n : n with { X = n.X ?? 0, Y = n.Y ?? 0 }, ids[i], ++z),
            };
            if (!built.IsSuccess) return Result<IReadOnlyList<string>>.Failure(built.Errors);
            var item = built.Value!;
            if (SetShared(item, n.Locked, n.FillOpacity, n.Valign, n.Font, n.FontSize) is { } sharedProblem)
                return Fail<IReadOnlyList<string>>(sharedProblem);
            if (n.Parent is { } parent) item["parent"] = keys.GetValueOrDefault(parent, parent);
            var link = n.Link is { } l && l.StartsWith(BoardLinks.ItemPrefix, StringComparison.Ordinal)
                && keys.TryGetValue(l[BoardLinks.ItemPrefix.Length..], out var linked) ? BoardLinks.ItemPrefix + linked : n.Link;
            if (BoardLinks.Set(document, item, link, n.Layer, allIds) is { } linkProblem) return Fail<IReadOnlyList<string>>(linkProblem);
            SetTree(item, treeParent is null ? null : BoardDocument.AsString(treeParent["id"]), n.TreeLayout, n.Collapsed);
            if (treeParent is not null && BoardTrees.CanBeNode(item) && BoardTrees.CanBeNode(treeParent))
                BoardTrees.Prepare(item, treeParent, n, ById(document));
            if (n.Members is { Count: > 0 } members)
            {
                var byId = ById(document);
                foreach (var member in members)
                {
                    if (!byId.TryGetValue(member, out var existing))
                        return Result<IReadOnlyList<string>>.Failure([BoardErrors.ItemNotFound(member)]);
                    existing["parent"] = ids[i];
                }
            }

            var problem = CheckKnownFields(item);
            if (problem is not null) return Result<IReadOnlyList<string>>.Failure([problem]);
            items.Add(item);
        }

        if (BoardTrees.Check(ById(document)) is { } treeProblem) return Fail<IReadOnlyList<string>>(treeProblem);
        BoardTrees.Layout(document);
        return Result<IReadOnlyList<string>>.Success(ids);
    }

    private static Result<JsonObject> NewBox(NewBoardItem n, string id, double z)
    {
        if (n.Type is not (Sticky or Shape or BoardStyle.Text))
            return Fail<JsonObject>($"type {n.Type} must be sticky, shape, text, icon, code, grid, card, connector, frame, swimlane, group, image or pen");
        if (n.Title is not null || n.Order is not null) return Fail<JsonObject>("title and order are for frames");
        if (n.From is not null || n.To is not null || n.Routing is not null || n.Label is not null || n.StrokeWidth is not null
            || n.Dash is not null || n.StartArrow is not null || n.EndArrow is not null)
            return Fail<JsonObject>("from, to, routing, label, strokeWidth, dash and arrows are for connectors");
        if (n.X is not { } x || n.Y is not { } y) return Fail<JsonObject>($"a {n.Type} needs x and y");
        var sticky = n.Type == Sticky;
        var free = n.Type == BoardStyle.Text;
        if ((sticky || free) && n.Shape is not null) return Fail<JsonObject>($"a {n.Type} has no shape");
        if ((sticky || free) && n.Stroke is not null) return Fail<JsonObject>($"a {n.Type} has no stroke");
        if (free && n.Sections is not null) return Fail<JsonObject>("sections are for shapes");

        // A catalog shape brings its size and colors (Q7 D3); one outside it keeps the basic defaults.
        var info = sticky || free ? null : ShapeCatalog.Find(n.Shape ?? "basic.rectangle");
        var style = new JsonObject { ["fill"] = n.Fill ?? (sticky ? "yellow" : free ? "none" : info?.Fill ?? "white") };
        if (!sticky && !free) style["stroke"] = n.Stroke ?? info?.Stroke ?? "gray";
        // A sticky note's text shrinks to fit it (W1 D3); a free text item's box grows with it instead.
        style["fontSize"] = sticky ? "auto" : "m";
        if (n.Align is not null) style["align"] = n.Align;
        var text = n.Text is null ? Result<JsonArray>.Success([]) : BoardText.Read(n.Text);
        if (!text.IsSuccess) return Result<JsonObject>.Failure(text.Errors);

        var item = new JsonObject
        {
            ["id"] = id,
            ["type"] = n.Type,
            ["x"] = x,
            ["y"] = y,
            ["w"] = n.W ?? (sticky ? 200 : free ? 240 : info?.W ?? 160),
            ["h"] = n.H ?? (sticky ? 200 : free ? TextHeight(text.Value!, n.FontSize) : info?.H ?? 100),
            ["rotation"] = 0,
            ["z"] = z,
            ["style"] = style,
            ["text"] = text.Value,
        };
        if (!sticky && !free) item["shape"] = n.Shape ?? "basic.rectangle";
        if (n.Sections is { Count: > 0 })
        {
            var sections = new JsonObject();
            if (BoardText.ReadSections(n.Sections, info, sections) is { } problem) return Result<JsonObject>.Failure([problem]);
            if (sections.Count > 0) item["sections"] = sections;
        }

        return Result<JsonObject>.Success(item);
    }

    /// <summary>
    /// A first height for a free text item: a line per paragraph. The web measures the real one when it draws the item
    /// (W1 D1).
    /// </summary>
    private static double TextHeight(JsonArray text, string? fontSize)
    {
        var px = fontSize switch { "s" => 14, "l" => 28, "xl" => 40, _ => 18 };
        return Math.Ceiling(Math.Max(1, text.Count) * px * 1.4 + 8);
    }

    /// <summary>
    /// The lock (W1 D2) and the shared styles (W1: fill opacity, vertical alignment, font, font size) on any item but a
    /// group; the text styles only on items with text, the fill opacity only on items with a fill.
    /// </summary>
    private static string? SetShared(JsonObject item, bool? locked, double? fillOpacity, string? valign, string? font, string? fontSize)
    {
        var type = BoardDocument.AsString(item["type"]);
        var id = BoardDocument.AsString(item["id"]);
        if (locked is not null && type == BoardContainers.Group) return $"{id} is a group: lock its members";
        var text = type is Sticky or Shape or BoardStyle.Text or BoardStructured.Card;
        if ((font ?? fontSize) is not null && type is BoardIcons.Type or BoardStructured.Grid) text = true;
        if (valign is not null && type == BoardStructured.Grid) return $"{id} is a grid: its cells' text starts at the top";
        if (type == BoardStructured.Code && (fillOpacity is not null || (valign ?? font ?? fontSize) is not null))
            return $"{id} is a code block: its look is its language, lineNumbers and codeTheme";
        if (valign is not null && type == BoardIcons.Type) return $"{id} is an icon: its label is always under it";
        if ((valign ?? font ?? fontSize) is not null && !text)
            return $"{id}: valign, font and fontSize are for sticky notes, shapes, text and icon labels";
        if (fillOpacity is not null && !(text || type is BoardContainers.Frame or BoardContainers.Swimlane or BoardStructured.Grid))
            return $"{id} has no fill";
        if (locked is { } isLocked)
        {
            if (isLocked) item["locked"] = true;
            else item.Remove("locked");
        }

        if (fillOpacity is { } opacity)
        {
            if (item["style"] is not JsonObject style) item["style"] = style = new JsonObject();
            style["fillOpacity"] = Math.Round(opacity, 2);
        }

        SetStyle(item, ("valign", valign), ("font", font), ("fontSize", fontSize));
        return null;
    }

    private static Result<JsonObject> NewImage(NewBoardItem n, string id, double z, IReadOnlyDictionary<string, BoardImageInfo>? images)
    {
        if (NotForMedia(n) is { } problem) return Fail<JsonObject>(problem);
        if (n.X is not { } x || n.Y is not { } y) return Fail<JsonObject>("an image needs x and y");
        if (n.Image is not { } imageId || images?.GetValueOrDefault(imageId) is not { } image)
            return Result<JsonObject>.Failure([BoardErrors.ImageNotFound]);
        var (fitW, fitH) = BoardMedia.Fit(image);
        // One side given: the other follows the image's proportions.
        var w = n.W ?? (n.H is { } h0 ? h0 * image.Width / image.Height : fitW);
        var h = n.H ?? (n.W is { } w0 ? w0 * image.Height / image.Width : fitH);
        return Result<JsonObject>.Success(new JsonObject
        {
            ["id"] = id, ["type"] = BoardMedia.Image, ["x"] = x, ["y"] = y, ["w"] = w, ["h"] = h, ["rotation"] = 0, ["z"] = z,
            ["image"] = imageId, ["name"] = image.Name,
        });
    }

    private static Result<JsonObject> NewPen(NewBoardItem n, string id, double z)
    {
        if (NotForMedia(n) is { } problem) return Fail<JsonObject>(problem);
        if (n.X is not { } x || n.Y is not { } y || n.W is not { } w || n.H is not { } h)
            return Fail<JsonObject>("a pen stroke needs x, y, w and h");
        if (n.Points is null) return Fail<JsonObject>("a pen stroke needs points");
        if (BoardMedia.CheckPoints(n.Points) is { } pointsProblem) return Fail<JsonObject>(pointsProblem);
        if (n.StrokeWidth is not null && !BoardMedia.Widths.Contains(n.StrokeWidth))
            return Fail<JsonObject>("strokeWidth must be s, m or l");
        return Result<JsonObject>.Success(new JsonObject
        {
            ["id"] = id, ["type"] = BoardMedia.Pen, ["x"] = x, ["y"] = y, ["w"] = w, ["h"] = h, ["rotation"] = 0, ["z"] = z,
            ["points"] = new JsonArray([.. n.Points.Select(p => (JsonNode)Math.Round(p, 4))]),
            ["style"] = new JsonObject { ["stroke"] = n.Stroke ?? "black", ["strokeWidth"] = n.StrokeWidth ?? "m" },
        });
    }

    /// <summary>
    /// An icon (W4 D1): square, 64 when no size is given, its label under it; a general icon in its stroke (black when
    /// none: ink in either theme), a logo in its fill (its brand color when none, D4).
    /// </summary>
    private static Result<JsonObject> NewIcon(NewBoardItem n, string id, double z)
    {
        if (BoardIcons.CheckName(n.Icon) is { } nameProblem) return Fail<JsonObject>(nameProblem);
        if (n.Shape is not null || n.Title is not null || n.Order is not null || n.From is not null || n.To is not null
            || n.Routing is not null || n.Label is not null || n.Dash is not null || n.StartArrow is not null
            || n.EndArrow is not null || n.StrokeWidth is not null || n.Sections is not null || n.Image is not null
            || n.Points is not null || n.FillOpacity is not null || n.Valign is not null)
            return Fail<JsonObject>("an icon takes its box, icon, text (its label), align, font, fontSize and color");
        if (n.X is not { } x || n.Y is not { } y) return Fail<JsonObject>("an icon needs x and y");
        if (n.W is { } w0 && n.H is { } h0 && w0 != h0) return Fail<JsonObject>("an icon is square: w and h must be equal");
        var icon = n.Icon!;
        var logo = BoardIcons.IsLogo(icon);
        if (logo && n.Stroke is not null) return Fail<JsonObject>("a logo's color is its fill");
        if (!logo && n.Fill is not null) return Fail<JsonObject>("a general icon's color is its stroke");
        var text = n.Text is null ? Result<JsonArray>.Success([]) : BoardText.Read(n.Text);
        if (!text.IsSuccess) return Result<JsonObject>.Failure(text.Errors);
        var size = n.W ?? n.H ?? BoardIcons.DefaultSize;
        var style = logo
            ? new JsonObject { ["fill"] = n.Fill ?? BoardIcons.BrandColor(icon) }
            : new JsonObject { ["stroke"] = n.Stroke ?? "black" };
        style["fontSize"] = "s";
        if (n.Align is not null) style["align"] = n.Align;
        return Result<JsonObject>.Success(new JsonObject
        {
            ["id"] = id, ["type"] = BoardIcons.Type, ["x"] = x, ["y"] = y, ["w"] = size, ["h"] = size, ["rotation"] = 0,
            ["z"] = z, ["icon"] = icon, ["style"] = style, ["text"] = text.Value,
        });
    }

    /// <summary>What an image or a pen stroke does not take.</summary>
    private static string? NotForMedia(NewBoardItem n) =>
        n.Shape is not null || n.Text is not null || n.Fill is not null || n.Align is not null || n.Title is not null
        || n.Order is not null || n.From is not null || n.To is not null || n.Routing is not null || n.Label is not null
        || n.Dash is not null || n.StartArrow is not null || n.EndArrow is not null
        || (n.Type == BoardMedia.Image && (n.Stroke is not null || n.StrokeWidth is not null))
            ? $"a {n.Type} takes only its box{(n.Type == BoardMedia.Pen ? ", points, stroke and strokeWidth" : " and image")}"
            : null;

    private static Result<JsonObject> NewFrame(NewBoardItem n, string id, double z, int number)
    {
        if (n.X is not { } x || n.Y is not { } y) return Fail<JsonObject>("a frame needs x and y");
        if (n.Shape is not null || n.Text is not null || n.Stroke is not null || n.Align is not null || n.From is not null
            || n.To is not null || n.Label is not null)
            return Fail<JsonObject>("a frame has a title, a fill and an order; it holds items through their parent");
        var item = new JsonObject
        {
            ["id"] = id,
            ["type"] = BoardContainers.Frame,
            ["x"] = x,
            ["y"] = y,
            ["w"] = n.W ?? 800,
            ["h"] = n.H ?? 600,
            ["rotation"] = 0,
            ["z"] = z,
            ["title"] = n.Title ?? $"Frame {number}",
            ["style"] = new JsonObject { ["fill"] = n.Fill ?? "white" },
        };
        if (n.Order is { } order) item["order"] = order;
        return Result<JsonObject>.Success(item);
    }

    private static Result<JsonObject> NewSwimlane(NewBoardItem n, string id, double z)
    {
        if (n.X is not { } x || n.Y is not { } y) return Fail<JsonObject>("a swimlane needs x and y");
        if (n.Shape is not null || n.Text is not null || n.Stroke is not null || n.Align is not null || n.Order is not null
            || n.From is not null || n.To is not null || n.Label is not null)
            return Fail<JsonObject>("a swimlane has a title, a direction, lanes and a fill; it holds items through their parent");
        var item = new JsonObject
        {
            ["id"] = id,
            ["type"] = BoardContainers.Swimlane,
            ["x"] = x,
            ["y"] = y,
            ["w"] = n.W ?? 1200,
            ["h"] = n.H ?? 600,
            ["rotation"] = 0,
            ["z"] = z,
            ["title"] = n.Title ?? string.Empty,
            ["direction"] = n.Direction ?? "horizontal",
            ["lanes"] = BoardContainers.LanesNode(n.Lanes ?? [new SwimlaneLane("Lane 1"), new SwimlaneLane("Lane 2")]),
            ["style"] = new JsonObject { ["fill"] = n.Fill ?? "white" },
        };
        return BoardContainers.CheckSwimlane(item) is { } problem ? Fail<JsonObject>(problem) : Result<JsonObject>.Success(item);
    }

    private static Result<JsonObject> NewGroup(NewBoardItem n, string id, double z)
    {
        if (n with { Type = BoardContainers.Group, Key = null, Parent = null, Members = null, Link = null, Layer = null } != new NewBoardItem(BoardContainers.Group))
            return Fail<JsonObject>("a group has only a key, a parent and members: items name it as their parent, or it names them");
        return Result<JsonObject>.Success(new JsonObject { ["id"] = id, ["type"] = BoardContainers.Group, ["z"] = z });
    }

    private static Result<JsonObject> NewConnector(NewBoardItem n, string id, double z, Dictionary<string, string> keys)
    {
        if (n.X is not null || n.Y is not null || n.W is not null || n.H is not null)
            return Fail<JsonObject>("a connector has no x, y, w or h: its ends place it");
        if (n.Shape is not null || n.Fill is not null || n.Text is not null || n.Align is not null)
            return Fail<JsonObject>("a connector has no shape, fill, text or align; its text is its label");
        if (n.From is null || n.To is null) return Fail<JsonObject>("a connector needs from and to");

        var item = new JsonObject
        {
            ["id"] = id,
            ["type"] = BoardConnectors.Type,
            ["z"] = z,
            ["from"] = End(n.From, keys),
            ["to"] = End(n.To, keys),
            ["routing"] = n.Routing ?? "straight",
            ["style"] = new JsonObject
            {
                ["stroke"] = n.Stroke ?? "gray",
                ["strokeWidth"] = n.StrokeWidth ?? "m",
                ["dash"] = n.Dash ?? "solid",
                ["startArrow"] = n.StartArrow ?? "none",
                ["endArrow"] = n.EndArrow ?? "triangle",
            },
        };
        if (n.Label is not null)
        {
            var label = BoardText.Read(n.Label);
            if (!label.IsSuccess) return Result<JsonObject>.Failure(label.Errors);
            item["label"] = label.Value;
        }

        if (n.Waypoints is { Count: > 0 } waypoints)
        {
            if (BoardConnectors.CheckWaypoints(waypoints) is { } problem) return Fail<JsonObject>(problem);
            item["waypoints"] = BoardConnectors.WaypointsNode(waypoints);
        }

        return Result<JsonObject>.Success(item);
    }

    /// <summary>An end as stored, a key of the call turned into the item's id.</summary>
    private static JsonObject End(ConnectorEnd end, IReadOnlyDictionary<string, string>? keys = null) =>
        BoardConnectors.EndNode(end.Item is { } key && keys?.TryGetValue(key, out var id) == true ? end with { Item = id } : end);

    public static Error? Update(JsonObject document, IReadOnlyList<BoardItemChange> changes)
    {
        var byId = ById(document);
        foreach (var c in changes)
        {
            if (!byId.TryGetValue(c.Id, out var item)) return BoardErrors.ItemNotFound(c.Id);
            var problem = BoardContainers.IsGroup(item) ? UpdateGroup(c)
                : BoardConnectors.IsConnector(item) ? UpdateConnector(item, c)
                : UpdateBox(item, c, byId);
            if (problem is not null) return problem;
            if (SetShared(item, c.Locked, c.FillOpacity, c.Valign, c.Font, c.FontSize) is { } sharedProblem)
                return BoardErrors.InvalidItem(sharedProblem);
            if (BoardLinks.Set(document, item, c.Link, c.Layer, byId.Keys) is { } linkProblem) return BoardErrors.InvalidItem(linkProblem);
            if (c.Parent is { } parent)
            {
                if (parent.Length == 0) item.Remove("parent");
                else item["parent"] = parent;
            }

            var wasBoth = BoardTrees.LayoutOf(item) == "both";
            SetTree(item, c.TreeParent, c.TreeLayout, c.Collapsed);
            if (c.TreeLayout == "both" && !wasBoth) BoardTrees.Balance(item, byId.Values);

            problem = CheckKnownFields(item);
            if (problem is not null) return problem;
        }

        if (BoardTrees.Check(byId) is { } treeProblem) return BoardErrors.InvalidItem(treeProblem);
        BoardTrees.Layout(document);
        return null;
    }

    /// <summary>The tree fields (W3): an empty parent takes the node out of its tree; collapsed false removes the flag.</summary>
    private static void SetTree(JsonObject item, string? treeParent, string? treeLayout, bool? collapsed)
    {
        if (treeParent is { Length: 0 }) item.Remove("treeParent");
        else if (treeParent is not null)
        {
            item["treeParent"] = treeParent;
            item.Remove("treeLayout");
        }

        if (treeLayout is not null) item["treeLayout"] = treeLayout;
        if (collapsed is true) item["collapsed"] = true;
        else if (collapsed is false) item.Remove("collapsed");
    }

    private static Error? UpdateGroup(BoardItemChange c) =>
        c with { Parent = null, Locked = null, Link = null, Layer = null } == new BoardItemChange(c.Id)
            ? null
            : BoardErrors.InvalidItem($"{c.Id} is a group: change its parent, or its members");

    private static Error? UpdateBox(JsonObject item, BoardItemChange c, IReadOnlyDictionary<string, JsonObject> byId)
    {
        var type = BoardDocument.AsString(item["type"]);
        if (type is BoardMedia.Image or BoardMedia.Pen) return UpdateMedia(item, type, c);
        if (BoardStructured.Is(type)) return BoardStructured.Update(item, c);
        if (BoardStructured.Misplaced(type!, c.Code, c.Language, c.LineNumbers, c.CodeTheme, c.Cells, c.Columns, c.Header, c.Back, c.Flipped, c.BackFill) is { } misplaced)
            return BoardErrors.InvalidItem($"{c.Id}: {misplaced}");
        var frame = type == BoardContainers.Frame;
        var pool = type == BoardContainers.Swimlane;
        if (c.Order is not null && !frame) return BoardErrors.InvalidItem($"{c.Id} is not a frame");
        if (c.Title is not null && !frame && !pool) return BoardErrors.InvalidItem($"{c.Id} is not a frame or a swimlane");
        if ((c.Lanes is not null || c.Direction is not null) && !pool) return BoardErrors.InvalidItem($"{c.Id} is not a swimlane");
        if (c.Sections is not null && type != Shape) return BoardErrors.InvalidItem($"{c.Id} is not a shape");
        if (frame && (c.Rotation is not null || c.Text is not null || c.Align is not null))
            return BoardErrors.InvalidItem($"{c.Id} is a frame: change its box, title, fill or order");
        if (pool && (c.Rotation is not null || c.Text is not null || c.Align is not null))
            return BoardErrors.InvalidItem($"{c.Id} is a swimlane: change its box, title, direction, lanes or fill");
        // A frame or a swimlane carries what is in it (Q4 D2: members keep board coordinates).
        if (frame || pool)
        {
            var dx = c.X is { } toX && BoardDocument.IsNumber(item["x"], out var fromX) ? toX - fromX : 0;
            var dy = c.Y is { } toY && BoardDocument.IsNumber(item["y"], out var fromY) ? toY - fromY : 0;
            if (dx != 0 || dy != 0)
                foreach (var member in BoardContainers.Descendants(byId, [c.Id])) Shift(byId[member], dx, dy);
            if (c.Title is not null)
            {
                if (c.Title.Length > BoardContainers.MaxTitleLength)
                    return BoardErrors.InvalidItem($"{c.Id}: title must be at most {BoardContainers.MaxTitleLength} characters");
                item["title"] = c.Title;
            }

            if (c.Order is { } order) item["order"] = order;
            if (c.Direction is not null) item["direction"] = c.Direction;
            if (c.Lanes is not null) item["lanes"] = BoardContainers.LanesNode(c.Lanes);
        }

        if (c.From is not null || c.To is not null || c.Routing is not null || c.Label is not null || c.StrokeWidth is not null
            || c.Dash is not null || c.StartArrow is not null || c.EndArrow is not null || c.Waypoints is not null)
            return BoardErrors.InvalidItem($"{c.Id} is not a connector");
        if (c.Shape is not null && type != Shape) return BoardErrors.InvalidItem($"{c.Id} is not a shape");
        if (type == BoardIcons.Type) return UpdateIcon(item, c);
        if (c.Icon is not null) return BoardErrors.InvalidItem($"{c.Id} is not an icon");
        if (c.Stroke is not null && type != Shape) return BoardErrors.InvalidItem($"{c.Id} has no stroke");

        if (c.X is { } x) item["x"] = x;
        if (c.Y is { } y) item["y"] = y;
        if (c.W is { } w) item["w"] = w;
        if (c.H is { } h) item["h"] = h;
        if (c.Rotation is { } r) item["rotation"] = ((r % 360) + 360) % 360;
        if (c.Text is not null)
        {
            var text = BoardText.Read(c.Text);
            if (!text.IsSuccess) return text.Errors[0];
            item["text"] = text.Value;
        }

        if (c.Shape is not null) item["shape"] = c.Shape;
        if (c.Sections is not null)
        {
            if (item["sections"] is not JsonObject sections) item["sections"] = sections = new JsonObject();
            if (BoardText.ReadSections(c.Sections, ShapeCatalog.Find(BoardDocument.AsString(item["shape"])), sections) is { } problem)
                return problem;
            if (sections.Count == 0) item.Remove("sections");
        }

        SetStyle(item, ("fill", c.Fill), ("stroke", c.Stroke), ("align", c.Align));
        return pool ? BoardContainers.CheckSwimlane(item) is { } poolProblem ? BoardErrors.InvalidItem($"{c.Id}: {poolProblem}") : null : null;
    }

    /// <summary>An icon's box (kept square: one side given sets both), label, icon and color (W4 D4).</summary>
    private static Error? UpdateIcon(JsonObject item, BoardItemChange c)
    {
        if (c.Title is not null || c.Order is not null || c.Sections is not null || c.Lanes is not null || c.Direction is not null)
            return BoardErrors.InvalidItem($"{c.Id} is an icon: change its box, icon, label or color");
        if (c.W is { } w0 && c.H is { } h0 && w0 != h0) return BoardErrors.InvalidItem($"{c.Id} is an icon: w and h must be equal");
        if (c.Icon is not null && BoardIcons.CheckName(c.Icon) is { } nameProblem) return BoardErrors.InvalidItem(nameProblem);
        var icon = c.Icon ?? BoardDocument.AsString(item["icon"]) ?? string.Empty;
        var logo = BoardIcons.IsLogo(icon);
        if (logo && c.Stroke is not null) return BoardErrors.InvalidItem($"{c.Id}: a logo's color is its fill");
        if (!logo && c.Fill is not null) return BoardErrors.InvalidItem($"{c.Id}: a general icon's color is its stroke");

        if (c.X is { } x) item["x"] = x;
        if (c.Y is { } y) item["y"] = y;
        if ((c.W ?? c.H) is { } size)
        {
            item["w"] = size;
            item["h"] = size;
        }

        if (c.Rotation is { } r) item["rotation"] = ((r % 360) + 360) % 360;
        if (c.Text is not null)
        {
            var text = BoardText.Read(c.Text);
            if (!text.IsSuccess) return text.Errors[0];
            item["text"] = text.Value;
        }

        if (c.Icon is not null && c.Icon != BoardDocument.AsString(item["icon"]))
        {
            item["icon"] = c.Icon;
            if (item["style"] is not JsonObject style) item["style"] = style = new JsonObject();
            style.Remove(logo ? "stroke" : "fill");
            if (logo) style["fill"] = BoardIcons.BrandColor(c.Icon);
            else style["stroke"] ??= "black";
        }

        SetStyle(item, ("fill", c.Fill), ("stroke", c.Stroke), ("align", c.Align));
        return null;
    }

    private static Error? UpdateMedia(JsonObject item, string type, BoardItemChange c)
    {
        var pen = type == BoardMedia.Pen;
        if (c.Text is not null || c.Fill is not null || c.Shape is not null || c.Align is not null || c.Title is not null
            || c.Order is not null || c.From is not null || c.To is not null || c.Routing is not null || c.Label is not null
            || c.Dash is not null || c.StartArrow is not null || c.EndArrow is not null || c.Waypoints is not null
            || (!pen && (c.Stroke is not null || c.StrokeWidth is not null || c.Points is not null)))
            return BoardErrors.InvalidItem($"{c.Id} is {(pen ? "a pen stroke: change its box, points or line" : "an image: change its box")}");
        if (c.Points is not null && BoardMedia.CheckPoints(c.Points) is { } problem) return BoardErrors.InvalidItem($"{c.Id}: {problem}");
        if (c.StrokeWidth is not null && !BoardMedia.Widths.Contains(c.StrokeWidth))
            return BoardErrors.InvalidItem($"{c.Id}: strokeWidth must be s, m or l");

        if (c.X is { } x) item["x"] = x;
        if (c.Y is { } y) item["y"] = y;
        if (c.W is { } w) item["w"] = w;
        if (c.H is { } h) item["h"] = h;
        if (c.Rotation is { } r) item["rotation"] = ((r % 360) + 360) % 360;
        if (c.Points is not null) item["points"] = new JsonArray([.. c.Points.Select(p => (JsonNode)Math.Round(p, 4))]);
        SetStyle(item, ("stroke", c.Stroke), ("strokeWidth", c.StrokeWidth));
        return null;
    }

    private static Error? UpdateConnector(JsonObject item, BoardItemChange c)
    {
        if (c.X is not null || c.Y is not null || c.W is not null || c.H is not null || c.Rotation is not null
            || c.Text is not null || c.Fill is not null || c.Shape is not null || c.Align is not null)
            return BoardErrors.InvalidItem($"{c.Id} is a connector: change its from, to, routing, label or line");

        if (c.From is not null) item["from"] = End(c.From);
        if (c.To is not null) item["to"] = End(c.To);
        if (c.Routing is not null && c.Routing != BoardDocument.AsString(item["routing"]) && c.Waypoints is null)
            item.Remove("waypoints");
        if (c.Routing is not null) item["routing"] = c.Routing;
        if (c.Waypoints is { Count: 0 }) item.Remove("waypoints");
        else if (c.Waypoints is not null)
        {
            if (BoardConnectors.CheckWaypoints(c.Waypoints) is { } problem) return BoardErrors.InvalidItem($"{c.Id}: {problem}");
            item["waypoints"] = BoardConnectors.WaypointsNode(c.Waypoints);
        }

        if (c.Label is not null)
        {
            var label = BoardText.Read(c.Label);
            if (!label.IsSuccess) return label.Errors[0];
            if (label.Value.Count == 0) item.Remove("label");
            else item["label"] = label.Value;
        }

        SetStyle(item, ("stroke", c.Stroke), ("strokeWidth", c.StrokeWidth), ("dash", c.Dash),
            ("startArrow", c.StartArrow), ("endArrow", c.EndArrow));
        return null;
    }

    /// <summary>Moves an item with a box, or a connector's free ends; a group moves through its members.</summary>
    internal static void Shift(JsonObject item, double dx, double dy)
    {
        if (BoardConnectors.IsConnector(item))
        {
            foreach (var side in new[] { "from", "to" })
                if (item[side] is JsonObject end && end["item"] is null
                    && BoardDocument.IsNumber(end["x"], out var x) && BoardDocument.IsNumber(end["y"], out var y))
                {
                    end["x"] = x + dx;
                    end["y"] = y + dy;
                }

            if (item["waypoints"] is JsonArray waypoints)
                for (var i = 0; i < waypoints.Count; i++)
                    if (BoardDocument.IsNumber(waypoints[i], out var v)) waypoints[i] = v + (i % 2 == 0 ? dx : dy);

            return;
        }

        if (BoardDocument.IsNumber(item["x"], out var ix)) item["x"] = ix + dx;
        if (BoardDocument.IsNumber(item["y"], out var iy)) item["y"] = iy + dy;
    }

    private static void SetStyle(JsonObject item, params (string Field, string? Value)[] fields)
    {
        if (fields.All(f => f.Value is null)) return;
        if (item["style"] is not JsonObject style) item["style"] = style = new JsonObject();
        foreach (var (field, value) in fields)
            if (value is not null) style[field] = value;
    }

    /// <summary>
    /// Removes the items, what frames and groups among them hold (Q4 D4), and the connectors attached to any of those
    /// (Q3 D3); returns every id removed. A group left without members goes too.
    /// </summary>
    public static Result<IReadOnlyList<string>> Delete(JsonObject document, IReadOnlyList<string> ids)
    {
        var items = BoardDocument.Items(document);
        var byId = ById(document);
        foreach (var id in ids)
            if (!byId.ContainsKey(id)) return Result<IReadOnlyList<string>>.Failure([BoardErrors.ItemNotFound(id)]);

        var gone = new HashSet<string>(ids, StringComparer.Ordinal);
        gone.UnionWith(BoardContainers.Descendants(byId, ids));
        gone.UnionWith(BoardTrees.Descendants(byId, [.. gone]));
        foreach (var (id, item) in byId)
            if (BoardConnectors.IsConnector(item) && (AttachedTo(item["from"], gone) || AttachedTo(item["to"], gone)))
                gone.Add(id);
        // Groups emptied by the removal go too, and their own groups after them.
        for (var emptied = true; emptied;)
        {
            emptied = false;
            var left = byId.Values.Where(i => !gone.Contains(BoardDocument.AsString(i["id"])!))
                .Select(BoardContainers.ParentOf).OfType<string>().ToHashSet(StringComparer.Ordinal);
            foreach (var (id, item) in byId)
                if (BoardContainers.IsGroup(item) && !gone.Contains(id) && !left.Contains(id)) emptied = gone.Add(id);
        }

        foreach (var id in gone) items.Remove(byId[id]);
        BoardTrees.Layout(document);
        return Result<IReadOnlyList<string>>.Success([.. gone]);
    }

    private static bool AttachedTo(JsonNode? end, HashSet<string> ids) =>
        BoardDocument.AsString(end?["item"]) is { } id && ids.Contains(id);

    private static Error? CheckKnownFields(JsonObject item)
    {
        var id = BoardDocument.AsString(item["id"]);
        foreach (var field in BoardConnectors.IsConnector(item) || BoardContainers.IsGroup(item) ? Array.Empty<string>() : ["w", "h"])
            if (!BoardDocument.IsNumber(item[field], out var size) || size <= 0)
                return BoardErrors.InvalidItem($"{id}: {field} must be positive");
        if (item["style"] is JsonObject style)
            foreach (var field in new[] { "fill", "stroke" })
                if (style[field] is { } color && !IsColor(BoardDocument.AsString(color))
                    && !(field == "fill" && BoardDocument.AsString(color) == "none"
                        && (BoardContainers.IsFrame(item) || BoardDocument.AsString(item["type"]) == BoardStyle.Text)))
                    return BoardErrors.InvalidItem($"{id}: {field} must be a palette color or #rrggbb");
        if (item["style"]?["align"] is { } align && !Alignments.Contains(BoardDocument.AsString(align)))
            return BoardErrors.InvalidItem($"{id}: align must be left, center or right");
        if (item["shape"] is { } shape && !ShapeName().IsMatch(BoardDocument.AsString(shape) ?? string.Empty))
            return BoardErrors.InvalidItem($"{id}: shape must be library.name, as basic.rectangle");
        return BoardStyle.Check(item) is { } styleProblem ? BoardErrors.InvalidItem($"{id}: {styleProblem}") : null;
    }

    public static bool IsColor(string? color) => color is not null && (Palette.Contains(color) || HexColor().IsMatch(color));

    private static double TopZ(JsonArray items) =>
        items.Select(i => BoardDocument.IsNumber(i?["z"], out var z) ? z : 0).DefaultIfEmpty(0).Max();

    private static Dictionary<string, JsonObject> ById(JsonObject document) =>
        BoardDocument.Items(document).OfType<JsonObject>()
            .ToDictionary(i => BoardDocument.AsString(i["id"]) ?? string.Empty, StringComparer.Ordinal);

    private static Result<T> Fail<T>(string problem) => Result<T>.Failure([BoardErrors.InvalidItem(problem)]);

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColor();

    [GeneratedRegex("^[a-z0-9-]+\\.[a-z0-9-]+$")]
    private static partial Regex ShapeName();
}
