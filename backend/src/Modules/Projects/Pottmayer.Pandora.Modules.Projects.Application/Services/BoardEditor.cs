using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// What the board use cases share: loading a board with the user's role checked, the default boards of the levels and
/// the sprint board, and building a board's DTO with its cards placed (<see cref="Board.PlaceCard"/>).
/// </summary>
public static class BoardEditor
{
    public static async Task<Result<(Project Project, Board Board)>> RequireBoardAsync(
        IDataContext ctx, string projectKey, Guid userId, Guid boardId, ProjectRole role, CancellationToken ct)
    {
        var access = await ProjectAccess.RequireAsync(ctx, projectKey, userId, role, ct);
        if (access.IsFailure) return Result<(Project, Board)>.Failure([.. access.Errors]);
        var board = await ctx.AcquireRepository<IBoardRepository>().FindInProjectAsync(access.Value!.Id, boardId, ct);
        return board is null
            ? Result<(Project, Board)>.Failure([BoardErrors.NotFound])
            : Result<(Project, Board)>.Success((access.Value!, board));
    }

    /// <summary>
    /// An admin's edit of a board: <paramref name="edit"/> gets the board and the project's types, checks and changes,
    /// or returns an error having changed nothing.
    /// </summary>
    public static async Task<Result<BoardDto>> EditAsync(
        IDataContext ctx, string projectKey, Guid userId, Guid boardId, Func<Board, IReadOnlyList<ItemType>, Error?> edit,
        CancellationToken ct)
    {
        var loaded = await RequireBoardAsync(ctx, projectKey, userId, boardId, ProjectRole.Admin, ct);
        if (loaded.IsFailure) return Result<BoardDto>.Failure([.. loaded.Errors]);
        var (project, board) = loaded.Value;
        var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, ct);
        if (edit(board, types) is { } error) return Result<BoardDto>.Failure([error]);
        return Result<BoardDto>.Success(await ToDtoAsync(ctx, project, board, types, userId, ct));
    }

    /// <summary>The default kanban of each level that has none yet, named after the level.</summary>
    public static IReadOnlyList<Board> MissingDefaultBoards(
        Guid projectId, IEnumerable<BacklogLevel> levels, IReadOnlyList<ItemType> types, IReadOnlyList<Board> boards,
        TimeProvider timeProvider) =>
        [.. levels.Where(l => !boards.Any(b => b.BacklogLevelId == l.Id && b.IsDefault))
                  .Select(l => Board.CreateKanban(projectId, l.Id, l.Name, isDefault: true, 0,
                      types.Where(t => t.BacklogLevelId == l.Id), timeProvider).Value!)];

    /// <param name="iterationId">
    /// The sprint whose items a sprint board shows; a sprint board without one shows no cards. Kanbans ignore it.
    /// </param>
    /// <summary>The project's sprint board when it has none yet and has a requirement level; else null.</summary>
    public static Board? MissingSprintBoard(
        Guid projectId, IEnumerable<BacklogLevel> levels, IReadOnlyList<ItemType> types, IReadOnlyList<Board> boards,
        TimeProvider timeProvider) =>
        boards.Any(b => b.IsSprint) || levels.FirstOrDefault(l => l.Kind == LevelKind.Requirement) is not { } level
            ? null
            : Board.CreateSprint(projectId, level.Id, types.Where(t => t.BacklogLevelId == level.Id), timeProvider);

    /// <param name="userId">The reader: <c>@me</c> in the board's filter and style rules.</param>
    public static async Task<BoardDto> ToDtoAsync(
        IDataContext ctx, Project project, Board board, IReadOnlyList<ItemType> types, Guid userId, CancellationToken ct,
        Guid? iterationId = null)
    {
        var boards = ctx.AcquireRepository<IBoardRepository>();
        var levelTypes = types.Where(t => t.BacklogLevelId == board.BacklogLevelId).ToList();
        var categories = Categories(types);
        var items = (await boards.ListItemsOfTypesAsync(project.Id, [.. levelTypes.Select(t => t.Id)], ct))
            .Where(i => categories.GetValueOrDefault(i.StateId) != StateCategory.Removed)
            .Where(i => !board.IsSprint || (iterationId is not null && i.IterationId == iterationId))
            .ToList();

        var filter = ReadFilter(board);
        var rules = ReadStyleRules(board);
        var (shown, styleColor) = await QueriesAsync(ctx, project, filter, rules, userId, ct);
        if (shown is not null) items = [.. items.Where(i => shown(i.Id))];
        var placed = (await boards.ListItemsAsync(board.Id, ct)).ToDictionary(p => p.ItemId);
        var children = (await boards.ChildStatesAsync([.. items.Select(i => i.Id)], ct)).ToLookup(c => c.ParentId, c => c.Category);
        var cards = items.Select(i => Card(board, i, placed.GetValueOrDefault(i.Id), categories, children[i.Id], project.Key, styleColor(i.Id))).ToList();

        BoardColumnDto Column(BoardColumn c)
        {
            var subtree = board.SubtreeOf(c).Select(x => x.Id).ToHashSet();
            return new BoardColumnDto(
                c.Id, c.ParentId, c.Name, c.Color, c.WipLimit, c.DefinitionOfDone, c.Position, board.IsLeaf(c),
                [.. c.States.Select(s => new BoardStateRefDto(s.ItemTypeId, s.StateId))], cards.Count(card => subtree.Contains(card.ColumnId)),
                [.. board.ChildrenOf(c.Id).Select(Column)]);
        }

        return new BoardDto(
            board.Id, project.Key, board.BacklogLevelId, board.Kind, board.Name, board.IsDefault, board.CardFields,
            [.. board.ChildrenOf(null).Select(Column)],
            [.. board.Lanes.OrderBy(l => l.Position).Select(l => new BoardLaneDto(l.Id, l.Name, l.IsDefault, l.Position))],
            cards,
            [.. board.UnmappedStates(levelTypes).Select(u => new BoardStateRefDto(u.ItemTypeId, u.StateId))],
            filter, rules);
    }

    /// <summary>
    /// The board's filter (null when it has none) and the color its style rules give each item.
    /// <paramref name="changed"/> stands in for its stored copy (an item changed in this unit of work, not saved yet).
    /// </summary>
    public static async Task<(Func<Guid, bool>? Shown, Func<Guid, string?> StyleColor)> QueriesAsync(
        IDataContext ctx, Project project, QueryNode? filter, IReadOnlyList<StyleRuleDto> rules, Guid userId, CancellationToken ct,
        WorkItem? changed = null)
    {
        if (filter is null && rules.Count == 0) return (null, _ => null);
        // ponytail: a stored condition that no longer compiles (its custom field was deleted) is skipped, not an error.
        var scope = await QueryRunner.LoadScopeAsync(ctx, project, userId, QueryRunner.Today(TimeProvider.System), ct);
        var compiledFilter = filter is null ? null : QueryCompiler.Compile(new Query(filter), scope).Value;
        var styles = rules.Select(r => (Compiled: QueryCompiler.Compile(new Query(r.Filter), scope).Value, r.Color))
                          .Where(r => r.Compiled is not null).ToList();
        var compiled = styles.Select(s => s.Compiled!).Append(compiledFilter).OfType<CompiledQuery>().ToList();
        var rows = (await QueryRunner.LoadRowsAsync(
            ctx, project, scope, compiled.Any(c => c.NeedsHistory), compiled.Any(c => c.NeedsLinks), ct, changed)).ToDictionary(r => r.Item.Id);
        Func<Guid, bool>? shown = compiledFilter is null ? null : id => rows.TryGetValue(id, out var row) && compiledFilter.Matches(row);
        return (shown, id => rows.TryGetValue(id, out var row) ? styles.FirstOrDefault(s => s.Compiled!.Matches(row)).Color : null);
    }

    public static QueryNode? ReadFilter(Board board) =>
        board.Filter is null ? null : JsonSerializer.Deserialize<QueryNode>(board.Filter, Query.Json);

    public static IReadOnlyList<StyleRuleDto> ReadStyleRules(Board board) =>
        JsonSerializer.Deserialize<List<StyleRuleDto>>(board.StyleRules, Query.Json) ?? [];

    public static IReadOnlyDictionary<Guid, StateCategory> Categories(IReadOnlyList<ItemType> types) =>
        types.SelectMany(t => t.States).ToDictionary(s => s.Id, s => s.Category);

    /// <param name="childStates">The state category of each child of the item.</param>
    public static BoardCardDto Card(
        Board board, WorkItem item, BoardItem? placed, IReadOnlyDictionary<Guid, StateCategory> categories,
        IEnumerable<StateCategory> childStates, string projectKey, string? styleColor = null)
    {
        var column = board.PlaceCard(item.ItemTypeId, item.StateId, placed?.ColumnId, categories);
        var lane = board.PlaceLane(placed?.LaneId);
        var children = childStates.Where(c => c != StateCategory.Removed).ToList();
        return new BoardCardDto(
            item.Id, $"{projectKey}-{item.Number}", item.Title, item.ItemTypeId, item.StateId, column.Id, lane.Id, item.Version,
            item.AssigneeId, item.Tags, item.StoryPoints, item.RemainingWork, item.DueDate, children.Count,
            children.Count(c => c == StateCategory.Completed), JsonSerializer.Deserialize<JsonElement>(item.Custom), item.Rank,
            styleColor);
    }
}
