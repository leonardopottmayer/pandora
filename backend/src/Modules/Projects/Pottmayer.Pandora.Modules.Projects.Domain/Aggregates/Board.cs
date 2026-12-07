using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A board of a backlog level (prj016) with its column tree (prj017, prj018) and lanes (prj019). Every edit checks
/// before it changes anything, since the unit of work saves even on a failure.
/// </summary>
public sealed class Board : AggregateRoot<Guid>
{
    public const string KanbanKind = "kanban";
    public const string SprintKind = "sprint";
    public const string SprintBoardName = "Sprint";
    public const int DefinitionOfDoneMaxLength = 1000;
    public const string DefaultLaneName = "Default";
    public const int MaxStyleRules = 20;

    /// <summary>The fields a card can show besides the project's custom fields (by id).</summary>
    public static readonly IReadOnlyList<string> SystemCardFields =
        ["id", "assignee", "tags", "storyPoints", "remainingWork", "childrenProgress", "dueDate"];

    /// <summary>The columns of a level that has no states yet: the states <c>CreateType</c> gives a new type.</summary>
    private static readonly string[] EmptyLevelColumns = ["New", "Active", "Resolved", "Closed"];

    public Guid ProjectId { get; private set; }
    public Guid BacklogLevelId { get; private set; }
    public string Kind { get; private set; } = KanbanKind;
    public string Name { get; private set; } = string.Empty;
    public string[] CardFields { get; private set; } = ["id", "assignee", "tags"];

    /// <summary>The automatic board of its level; it cannot be deleted.</summary>
    public bool IsDefault { get; private set; }

    public int Position { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>The query tree (JSON) a card must match to show, on top of level and sprint; null shows every card.</summary>
    public string? Filter { get; private set; }

    /// <summary>The style rules as JSON, <c>[{ filter, color }]</c>: a card takes the color of the first rule it matches.</summary>
    public string StyleRules { get; private set; } = "[]";

    private readonly List<BoardColumn> _columns = [];

    /// <summary>Every column of the tree, flat; the tree comes from <see cref="BoardColumn.ParentId"/>.</summary>
    public IReadOnlyList<BoardColumn> Columns => _columns;

    private readonly List<BoardLane> _lanes = [];
    public IReadOnlyList<BoardLane> Lanes => _lanes;

    public BoardLane DefaultLane => _lanes.First(l => l.IsDefault);

    private Board() { }

    /// <summary>
    /// A kanban with the default columns of <paramref name="levelTypes"/> (the types of its level) and one default lane.
    /// </summary>
    public static Result<Board> CreateKanban(
        Guid projectId, Guid backlogLevelId, string name, bool isDefault, int position, IEnumerable<ItemType> levelTypes,
        TimeProvider timeProvider)
    {
        if (ItemType.CleanName(name) is not { } clean) return Result<Board>.Failure([BoardErrors.InvalidName]);
        var board = new Board
        {
            Id = Guid.CreateVersion7(), ProjectId = projectId, BacklogLevelId = backlogLevelId, Name = clean, IsDefault = isDefault,
            Position = position, CreatedAt = timeProvider.GetUtcNow(),
        };
        board.AddDefaultColumns([.. levelTypes.OrderBy(t => t.Position)]);
        board._lanes.Add(BoardLane.Create(board.Id, DefaultLaneName, isDefault: true, 0));
        return Result<Board>.Success(board);
    }

    /// <summary>
    /// The project's one sprint board, on its requirement level: the J3 engine, but its cards are the items of the
    /// sprint chosen when it is read.
    /// </summary>
    public static Board CreateSprint(Guid projectId, Guid requirementLevelId, IEnumerable<ItemType> levelTypes, TimeProvider timeProvider)
    {
        var board = CreateKanban(projectId, requirementLevelId, SprintBoardName, isDefault: false, 0, levelTypes, timeProvider).Value!;
        board.Kind = SprintKind;
        return board;
    }

    public bool IsSprint => Kind == SprintKind;

    /// <summary>
    /// One leaf per distinct state name (case-insensitive) of the types, removed states left out, in category then
    /// position order. Each type maps, in each leaf, its state of that name, or else its first state of the leaf's
    /// category, so every state of every type lands on at least one leaf.
    /// </summary>
    private void AddDefaultColumns(IReadOnlyList<ItemType> types)
    {
        var leaves = types
            .SelectMany(t => t.States.Where(s => s.Category != StateCategory.Removed))
            .OrderBy(s => CategoryOrder(s.Category)).ThenBy(s => s.Position)
            .DistinctBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (leaves.Count == 0)
        {
            for (var i = 0; i < EmptyLevelColumns.Length; i++)
                _columns.Add(BoardColumn.Create(Id, null, EmptyLevelColumns[i], null, null, null, i));
            return;
        }

        for (var i = 0; i < leaves.Count; i++)
        {
            var leaf = leaves[i];
            var column = BoardColumn.Create(Id, null, leaf.Name, null, null, null, i);
            var mappings = new List<(Guid, Guid)>();
            foreach (var type in types)
            {
                var states = type.States.Where(s => s.Category != StateCategory.Removed).OrderBy(s => s.Position).ToList();
                var mapped = states.FirstOrDefault(s => string.Equals(s.Name, leaf.Name, StringComparison.OrdinalIgnoreCase))
                             ?? states.FirstOrDefault(s => s.Category == leaf.Category);
                if (mapped is not null) mappings.Add((type.Id, mapped.Id));
            }
            column.SetStates(mappings);
            _columns.Add(column);
        }
    }

    private static int CategoryOrder(StateCategory category) => StateCategory.All.ToList().IndexOf(category);

    /// <summary>Sets the name and the fields a card shows; a custom field goes by its id, one of <paramref name="customFieldIds"/>.</summary>
    public Error? Edit(string name, IReadOnlyList<string> cardFields, IReadOnlyCollection<Guid> customFieldIds)
    {
        if (ItemType.CleanName(name) is not { } clean) return BoardErrors.InvalidName;
        var fields = new List<string>();
        foreach (var field in cardFields)
        {
            if (SystemCardFields.Contains(field)) fields.Add(field);
            else if (Guid.TryParse(field, out var id) && customFieldIds.Contains(id)) fields.Add(id.ToString());
            else return BoardErrors.InvalidCardField;
        }

        (Name, CardFields) = (clean, [.. fields.Distinct()]);
        return null;
    }

    /// <summary>Sets the filter and the style rules; the handler checks the queries and colors first.</summary>
    public void SetQueries(string? filter, string styleRules) => (Filter, StyleRules) = (filter, styleRules);

    // ---- the column tree ----

    public BoardColumn? FindColumn(Guid columnId) => _columns.FirstOrDefault(c => c.Id == columnId);

    public IReadOnlyList<BoardColumn> ChildrenOf(Guid? parentId) =>
        [.. _columns.Where(c => c.ParentId == parentId).OrderBy(c => c.Position)];

    public bool IsLeaf(BoardColumn column) => _columns.All(c => c.ParentId != column.Id);

    /// <summary>The leaves in tree order: depth-first, siblings by position.</summary>
    public IReadOnlyList<BoardColumn> Leaves()
    {
        var leaves = new List<BoardColumn>();
        void Walk(Guid? parentId)
        {
            foreach (var column in ChildrenOf(parentId))
            {
                if (IsLeaf(column)) leaves.Add(column);
                else Walk(column.Id);
            }
        }
        Walk(null);
        return leaves;
    }

    /// <summary>The column and every column below it.</summary>
    public IReadOnlyList<BoardColumn> SubtreeOf(BoardColumn column) =>
        [column, .. ChildrenOf(column.Id).SelectMany(SubtreeOf)];

    /// <summary>
    /// Appends a column to <paramref name="parentId"/>'s children (null: the top). A leaf parent becomes a group and
    /// its state mappings move to the new column.
    /// </summary>
    public Result<BoardColumn> AddColumn(Guid? parentId, string name, string? color, int? wipLimit, string? definitionOfDone)
    {
        var values = CheckColumn(name, color, wipLimit, definitionOfDone);
        if (values.IsFailure) return Result<BoardColumn>.Failure([.. values.Errors]);
        BoardColumn? parent = null;
        if (parentId is { } pid && (parent = FindColumn(pid)) is null) return Result<BoardColumn>.Failure([BoardErrors.ColumnNotFound]);

        var (cleanName, cleanColor, cleanDod) = values.Value;
        var column = BoardColumn.Create(Id, parentId, cleanName, cleanColor, wipLimit, cleanDod, ChildrenOf(parentId).Count);
        if (parent is not null && IsLeaf(parent))
        {
            column.SetStates([.. parent.States.Select(s => (s.ItemTypeId, s.StateId))]);
            parent.SetStates([]);
        }
        _columns.Add(column);
        return Result<BoardColumn>.Success(column);
    }

    public Error? EditColumn(Guid columnId, string name, string? color, int? wipLimit, string? definitionOfDone)
    {
        if (FindColumn(columnId) is not { } column) return BoardErrors.ColumnNotFound;
        var values = CheckColumn(name, color, wipLimit, definitionOfDone);
        if (values.IsFailure) return values.Errors.First();
        var (cleanName, cleanColor, cleanDod) = values.Value;
        column.Edit(cleanName, cleanColor, wipLimit, cleanDod);
        return null;
    }

    /// <summary>
    /// Puts a column under <paramref name="parentId"/> (null: the top) at <paramref name="position"/> among its new
    /// siblings. A leaf that becomes a group loses its mappings, since only leaves map states.
    /// </summary>
    public Error? MoveColumn(Guid columnId, Guid? parentId, int position)
    {
        if (FindColumn(columnId) is not { } column) return BoardErrors.ColumnNotFound;
        BoardColumn? parent = null;
        if (parentId is { } pid && (parent = FindColumn(pid)) is null) return BoardErrors.ColumnNotFound;
        if (parent is not null && SubtreeOf(column).Contains(parent)) return BoardErrors.InvalidColumnParent;

        if (parent is not null && IsLeaf(parent)) parent.SetStates([]);
        var oldParentId = column.ParentId;
        var siblings = ChildrenOf(parentId).Where(c => c.Id != column.Id).ToList();
        siblings.Insert(Math.Clamp(position, 0, siblings.Count), column);
        for (var i = 0; i < siblings.Count; i++) siblings[i].MoveTo(parentId, i);
        if (oldParentId != parentId) Renumber(oldParentId);
        return null;
    }

    /// <summary>Removes a column with its subtree; the board keeps at least one column.</summary>
    public Error? RemoveColumn(Guid columnId)
    {
        if (FindColumn(columnId) is not { } column) return BoardErrors.ColumnNotFound;
        var subtree = SubtreeOf(column);
        if (subtree.Count == _columns.Count) return BoardErrors.LastColumn;

        _columns.RemoveAll(subtree.Contains);
        Renumber(column.ParentId);
        return null;
    }

    /// <summary>
    /// Replaces a leaf's mappings: one state per type, each type of <paramref name="levelTypes"/> and each state its own.
    /// </summary>
    public Error? MapStates(Guid columnId, IReadOnlyList<(Guid ItemTypeId, Guid StateId)> mappings, IReadOnlyList<ItemType> levelTypes)
    {
        if (FindColumn(columnId) is not { } column) return BoardErrors.ColumnNotFound;
        if (!IsLeaf(column)) return BoardErrors.NotALeaf;
        if (mappings.Select(m => m.ItemTypeId).Distinct().Count() != mappings.Count) return BoardErrors.InvalidMapping;
        if (mappings.Any(m => levelTypes.FirstOrDefault(t => t.Id == m.ItemTypeId)?.FindState(m.StateId) is null))
            return BoardErrors.InvalidMapping;

        column.SetStates(mappings);
        return null;
    }

    private void Renumber(Guid? parentId)
    {
        var siblings = ChildrenOf(parentId);
        for (var i = 0; i < siblings.Count; i++) siblings[i].MoveTo(parentId, i);
    }

    private static Result<(string Name, string? Color, string? DefinitionOfDone)> CheckColumn(
        string name, string? color, int? wipLimit, string? definitionOfDone)
    {
        if (ItemType.CleanName(name) is not { } clean) return Result<(string, string?, string?)>.Failure([BoardErrors.InvalidName]);
        var cleanColor = string.IsNullOrWhiteSpace(color) ? null : color.Trim();
        if (cleanColor is not null && !ItemType.IsColor(cleanColor)) return Result<(string, string?, string?)>.Failure([BoardErrors.InvalidColor]);
        if (wipLimit is <= 0) return Result<(string, string?, string?)>.Failure([BoardErrors.InvalidWipLimit]);
        var dod = string.IsNullOrWhiteSpace(definitionOfDone) ? null : definitionOfDone.Trim();
        if (dod is { Length: > DefinitionOfDoneMaxLength }) return Result<(string, string?, string?)>.Failure([BoardErrors.InvalidDefinitionOfDone]);
        return Result<(string, string?, string?)>.Success((clean, cleanColor?.ToUpperInvariant(), dod));
    }

    // ---- lanes ----

    public BoardLane? FindLane(Guid laneId) => _lanes.FirstOrDefault(l => l.Id == laneId);

    public Result<BoardLane> AddLane(string name)
    {
        if (ItemType.CleanName(name) is not { } clean) return Result<BoardLane>.Failure([BoardErrors.InvalidName]);
        var lane = BoardLane.Create(Id, clean, isDefault: false, _lanes.Count == 0 ? 0 : _lanes.Max(l => l.Position) + 1);
        _lanes.Add(lane);
        return Result<BoardLane>.Success(lane);
    }

    public Error? RenameLane(Guid laneId, string name)
    {
        if (FindLane(laneId) is not { } lane) return BoardErrors.LaneNotFound;
        if (ItemType.CleanName(name) is not { } clean) return BoardErrors.InvalidName;
        lane.Rename(clean);
        return null;
    }

    /// <summary>Orders the lanes as <paramref name="ids"/>, which must name each lane once.</summary>
    public Error? ReorderLanes(IReadOnlyList<Guid> ids)
    {
        if (!ItemType.IsPermutation(ids, _lanes.Select(l => l.Id))) return BoardErrors.LaneNotFound;
        for (var i = 0; i < ids.Count; i++) FindLane(ids[i])!.MoveTo(i);
        return null;
    }

    /// <summary>Removes a lane other than the default one; its cards fall back to the default lane.</summary>
    public Error? RemoveLane(Guid laneId)
    {
        if (FindLane(laneId) is not { } lane) return BoardErrors.LaneNotFound;
        if (lane.IsDefault) return BoardErrors.DefaultLane;
        _lanes.Remove(lane);
        var ordered = _lanes.OrderBy(l => l.Position).ToList();
        for (var i = 0; i < ordered.Count; i++) ordered[i].MoveTo(i);
        return null;
    }

    // ---- cards ----

    /// <summary>
    /// The leaf a card sits in: the stored one while it still maps the item's state for its type; else the first leaf
    /// mapped to that state; else the first leaf mapping a state of the same category; else the first leaf.
    /// </summary>
    /// <param name="categories">The category of every state of the project, by id.</param>
    public BoardColumn PlaceCard(Guid itemTypeId, Guid stateId, Guid? storedColumnId, IReadOnlyDictionary<Guid, StateCategory> categories)
    {
        var leaves = Leaves();
        if (storedColumnId is { } stored && leaves.FirstOrDefault(l => l.Id == stored) is { } kept && kept.StateFor(itemTypeId) == stateId)
            return kept;
        if (leaves.FirstOrDefault(l => l.StateFor(itemTypeId) == stateId) is { } mapped) return mapped;
        if (categories.TryGetValue(stateId, out var category)
            && leaves.FirstOrDefault(l => l.States.Any(s => categories.GetValueOrDefault(s.StateId) == category)) is { } similar)
            return similar;
        return leaves[0];
    }

    /// <summary>The stored lane while it exists, else the default lane.</summary>
    public BoardLane PlaceLane(Guid? storedLaneId) =>
        storedLaneId is { } id && FindLane(id) is { } lane ? lane : DefaultLane;

    /// <summary>The states of <paramref name="levelTypes"/>, removed ones aside, that no leaf maps.</summary>
    public IReadOnlyList<(Guid ItemTypeId, Guid StateId)> UnmappedStates(IEnumerable<ItemType> levelTypes)
    {
        var leaves = Leaves();
        return [.. levelTypes.OrderBy(t => t.Position)
            .SelectMany(t => t.States.Where(s => s.Category != StateCategory.Removed).OrderBy(s => s.Position)
                .Where(s => leaves.All(l => l.StateFor(t.Id) != s.Id))
                .Select(s => (t.Id, s.Id)))];
    }
}
