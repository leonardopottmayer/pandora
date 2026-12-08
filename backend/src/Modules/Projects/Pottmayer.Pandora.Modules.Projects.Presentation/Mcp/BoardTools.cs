using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AddColumn;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AddLane;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateBoard;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteBoard;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteColumn;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteLane;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.MapColumnStates;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveCard;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveColumn;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderLanes;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateBoard;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateColumn;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateLane;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBoard;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBoards;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItem;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>
/// A project's kanban boards as MCP tools: one default board per backlog level plus extra ones, a column tree whose
/// leaves map one state per item type, lanes, and moving cards. Only the project's admins change a board; members
/// move cards.
/// </summary>
[McpServerToolType]
public sealed class BoardTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string KeyHint = "The project key, such as PAN.";

    private const string ColorHint = "A hex color such as #3366FF.";

    private const string CardFieldsHint = "The fields a card shows: id, assignee, tags, storyPoints, remainingWork, childrenProgress, dueDate, or a custom field id.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_list_boards", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists a project's boards by backlog level, the default board of each level first.")]
    [RequiresPermission(ProjectsPermissions.Projects.Read)]
    public async Task<IReadOnlyList<BoardSummaryDto>> ListBoardsAsync([Description(KeyHint)] string key, CancellationToken ct = default) =>
        (await sender.Send(new GetBoardsQuery(new GetBoardsInput(UserId, key)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_board", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a board: its column tree (leaves map a state per item type), lanes, and its cards by rank, each with its columnId and laneId. The sprint board (kind sprint) shows the items of the sprint given in iterationId. Type and state names come from projects_get_project.")]
    [RequiresPermission(ProjectsPermissions.Projects.Read)]
    public async Task<BoardDto> GetBoardAsync(
        [Description(KeyHint)] string key, Guid boardId,
        [Description("For the sprint board: the sprint whose items to show. Kanbans ignore it.")] Guid? iterationId = null,
        CancellationToken ct = default) =>
        (await sender.Send(new GetBoardQuery(new GetBoardInput(UserId, key, boardId, iterationId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_create_board", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds an extra kanban board to a backlog level, with one column per state of the level's types and a default lane.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> CreateBoardAsync([Description(KeyHint)] string key, Guid backlogLevelId, string name, CancellationToken ct = default) =>
        (await sender.Send(new CreateBoardCommand(new CreateBoardInput(UserId, key, backlogLevelId, name)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_board", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a board, sets the fields its cards show, its filter or its style rules; only the arguments given change. The filter and each rule's filter are query trees as projects_run_query takes them.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> UpdateBoardAsync(
        [Description(KeyHint)] string key, Guid boardId, string? name = null, [Description(CardFieldsHint)] string[]? cardFields = null,
        [Description("The query tree a card must match to show, such as {\"field\":\"assignee\",\"op\":\"eq\",\"value\":\"@me\"}; JSON null removes it.")] JsonElement? filter = null,
        [Description("The style rules, replacing the current ones: [{ filter, color }] with a query tree and a hex color such as #E53935; at most 20, the first match colors a card. [] removes them.")] JsonElement? styleRules = null,
        CancellationToken ct = default)
    {
        var board = (await sender.Send(new GetBoardQuery(new GetBoardInput(UserId, key, boardId)), ct)).Unwrap();
        var newFilter = filter is { } f ? QueryJson.Read<QueryNode?>(f) : board.Filter;
        var newRules = styleRules is { } r ? QueryJson.Read<List<StyleRuleDto>>(r) ?? [] : board.StyleRules;
        return (await sender.Send(new UpdateBoardCommand(new UpdateBoardInput(
            UserId, key, boardId, name ?? board.Name, cardFields ?? [.. board.CardFields], newFilter, newRules)), ct)).Unwrap();
    }

    [McpServerTool(Name = "projects_delete_board", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an extra board. The default board of a level cannot be deleted.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<bool> DeleteBoardAsync([Description(KeyHint)] string key, Guid boardId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteBoardCommand(new DeleteBoardInput(UserId, key, boardId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_add_column", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds a column at the end of a column's children, or of the top row. Adding under a leaf turns it into a group and its state mappings move to the new column.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> AddColumnAsync(
        [Description(KeyHint)] string key, Guid boardId, string name,
        [Description("The column to add under; omit to add at the top.")] Guid? parentId = null,
        [Description(ColorHint)] string? color = null, [Description("Shown, not enforced; counts every card below a group.")] int? wipLimit = null,
        [Description("Plain text, at most 1000 characters.")] string? definitionOfDone = null, CancellationToken ct = default) =>
        (await sender.Send(new AddColumnCommand(new AddColumnInput(UserId, key, boardId, parentId, name, color, wipLimit, definitionOfDone)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_column", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Sets a column's name, color, WIP limit and definition of done. Optional values left out are cleared.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> UpdateColumnAsync(
        [Description(KeyHint)] string key, Guid boardId, Guid columnId, string name, [Description(ColorHint)] string? color = null,
        int? wipLimit = null, string? definitionOfDone = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateColumnCommand(new UpdateColumnInput(UserId, key, boardId, columnId, name, color, wipLimit, definitionOfDone)), ct)).Unwrap();

    [McpServerTool(Name = "projects_move_column", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves a column with its subtree under another column (or to the top) at a 0-based position among its new siblings. A column cannot go under one of its own columns.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> MoveColumnAsync(
        [Description(KeyHint)] string key, Guid boardId, Guid columnId, int position,
        [Description("The new parent; omit to move to the top.")] Guid? parentId = null, CancellationToken ct = default) =>
        (await sender.Send(new MoveColumnCommand(new MoveColumnInput(UserId, key, boardId, columnId, parentId, position)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_column", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes a column with every column below it; the board keeps at least one column. Its cards fall back to the leaves mapped to their states.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> DeleteColumnAsync([Description(KeyHint)] string key, Guid boardId, Guid columnId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteColumnCommand(new DeleteColumnInput(UserId, key, boardId, columnId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_map_column_states", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces the states a leaf column maps: at most one state per item type of the board's level. Several leaves may share a state.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> MapColumnStatesAsync(
        [Description(KeyHint)] string key, Guid boardId, Guid columnId,
        [Description("Pairs of itemTypeId and stateId, from projects_get_project.")] BoardStateRefDto[] mappings, CancellationToken ct = default) =>
        (await sender.Send(new MapColumnStatesCommand(new MapColumnStatesInput(UserId, key, boardId, columnId, mappings)), ct)).Unwrap();

    [McpServerTool(Name = "projects_add_lane", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds a swimlane at the bottom of a board.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> AddLaneAsync([Description(KeyHint)] string key, Guid boardId, string name, CancellationToken ct = default) =>
        (await sender.Send(new AddLaneCommand(new AddLaneInput(UserId, key, boardId, name)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_lane", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a swimlane.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> UpdateLaneAsync([Description(KeyHint)] string key, Guid boardId, Guid laneId, string name, CancellationToken ct = default) =>
        (await sender.Send(new UpdateLaneCommand(new UpdateLaneInput(UserId, key, boardId, laneId, name)), ct)).Unwrap();

    [McpServerTool(Name = "projects_reorder_lanes", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Orders a board's swimlanes, top first.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> ReorderLanesAsync(
        [Description(KeyHint)] string key, Guid boardId, [Description("Every lane id of the board, top first.")] Guid[] ids, CancellationToken ct = default) =>
        (await sender.Send(new ReorderLanesCommand(new ReorderLanesInput(UserId, key, boardId, ids)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_lane", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a swimlane; its cards go to the default lane, which cannot be deleted.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BoardDto> DeleteLaneAsync([Description(KeyHint)] string key, Guid boardId, Guid laneId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteLaneCommand(new DeleteLaneInput(UserId, key, boardId, laneId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_move_card", OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves an item's card to a leaf column (and lane) of a board. A leaf with another state changes the item's state through its workflow; give a reason when the transition has reasons.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<BoardCardDto> MoveCardAsync(
        [Description("The item's key, such as PAN-12.")] string itemKey, Guid boardId, Guid columnId,
        [Description("Omit to keep the card's lane.")] Guid? laneId = null,
        [Description("One of the transition's reasons.")] string? reason = null, CancellationToken ct = default)
    {
        var item = (await sender.Send(new GetItemQuery(new GetItemInput(UserId, itemKey)), ct)).Unwrap();
        var projectKey = ItemKey.TryParse(itemKey)!.ProjectKey;
        return (await sender.Send(new MoveCardCommand(new MoveCardInput(
            UserId, projectKey, boardId, item.Id, item.Version, columnId, laneId, reason)), ct)).Unwrap();
    }
}
