using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
using Pottmayer.Pandora.Modules.Projects.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Controllers;

/// <summary>
/// A project's boards (kanbans and the sprint board): the column tree and its state mappings, lanes, and moving cards. Reading needs a reader;
/// editing a board, an admin; moving a card, a member.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{key}/boards")]
public sealed class BoardsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    /// <summary>The project's boards by level, default ones first; creates the default board a level lacks.</summary>
    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<BoardSummaryDto>>]
    public async Task<IActionResult> ListAsync(string key, CancellationToken ct)
        => (await sender.Send(new GetBoardsQuery(new GetBoardsInput(UserId, key)), ct)).ToActionResult(errorMapper);

    /// <summary>Adds an extra kanban to a level, with the default columns and lane.</summary>
    [HttpPost]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> CreateAsync(string key, CreateBoardRequest r, CancellationToken ct)
        => (await sender.Send(new CreateBoardCommand(new CreateBoardInput(UserId, key, r.BacklogLevelId, r.Name)), ct)).ToActionResult(errorMapper);

    /// <summary>A board with its cards by rank; a sprint board shows the items of <paramref name="iterationId"/>, none without it.</summary>
    [HttpGet("{boardId:guid}")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> GetAsync(string key, Guid boardId, [FromQuery] Guid? iterationId, CancellationToken ct)
        => (await sender.Send(new GetBoardQuery(new GetBoardInput(UserId, key, boardId, iterationId)), ct)).ToActionResult(errorMapper);

    [HttpPut("{boardId:guid}")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> UpdateAsync(string key, Guid boardId, UpdateBoardRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateBoardCommand(new UpdateBoardInput(UserId, key, boardId, r.Name, r.CardFields ?? [], r.Filter, r.StyleRules)), ct))
            .ToActionResult(errorMapper);

    /// <summary>Deletes an extra board; 409 for the default board of a level and for the sprint board.</summary>
    [HttpDelete("{boardId:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(string key, Guid boardId, CancellationToken ct)
        => (await sender.Send(new DeleteBoardCommand(new DeleteBoardInput(UserId, key, boardId)), ct)).ToActionResult(errorMapper);

    /// <summary>Appends a column to a column's children or to the top.</summary>
    [HttpPost("{boardId:guid}/columns")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> AddColumnAsync(string key, Guid boardId, AddColumnRequest r, CancellationToken ct)
        => (await sender.Send(new AddColumnCommand(new AddColumnInput(
            UserId, key, boardId, r.ParentId, r.Name, r.Color, r.WipLimit, r.DefinitionOfDone)), ct)).ToActionResult(errorMapper);

    [HttpPut("{boardId:guid}/columns/{columnId:guid}")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> UpdateColumnAsync(string key, Guid boardId, Guid columnId, UpdateColumnRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateColumnCommand(new UpdateColumnInput(
            UserId, key, boardId, columnId, r.Name, r.Color, r.WipLimit, r.DefinitionOfDone)), ct)).ToActionResult(errorMapper);

    /// <summary>Moves a column with its subtree under another parent (or the top) at a 0-based position.</summary>
    [HttpPost("{boardId:guid}/columns/{columnId:guid}/move")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> MoveColumnAsync(string key, Guid boardId, Guid columnId, MoveColumnRequest r, CancellationToken ct)
        => (await sender.Send(new MoveColumnCommand(new MoveColumnInput(UserId, key, boardId, columnId, r.ParentId, r.Position)), ct))
            .ToActionResult(errorMapper);

    /// <summary>Removes a column with its subtree; the board keeps at least one column.</summary>
    [HttpDelete("{boardId:guid}/columns/{columnId:guid}")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> DeleteColumnAsync(string key, Guid boardId, Guid columnId, CancellationToken ct)
        => (await sender.Send(new DeleteColumnCommand(new DeleteColumnInput(UserId, key, boardId, columnId)), ct)).ToActionResult(errorMapper);

    /// <summary>Replaces a leaf's state mappings, one per item type of the board's level.</summary>
    [HttpPut("{boardId:guid}/columns/{columnId:guid}/states")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> MapColumnStatesAsync(
        string key, Guid boardId, Guid columnId, IReadOnlyList<ColumnStateRequest> r, CancellationToken ct)
        => (await sender.Send(new MapColumnStatesCommand(new MapColumnStatesInput(
            UserId, key, boardId, columnId, [.. r.Select(m => new BoardStateRefDto(m.ItemTypeId, m.StateId))])), ct)).ToActionResult(errorMapper);

    [HttpPost("{boardId:guid}/lanes")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> AddLaneAsync(string key, Guid boardId, LaneRequest r, CancellationToken ct)
        => (await sender.Send(new AddLaneCommand(new AddLaneInput(UserId, key, boardId, r.Name)), ct)).ToActionResult(errorMapper);

    [HttpPut("{boardId:guid}/lanes/{laneId:guid}")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> UpdateLaneAsync(string key, Guid boardId, Guid laneId, LaneRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateLaneCommand(new UpdateLaneInput(UserId, key, boardId, laneId, r.Name)), ct)).ToActionResult(errorMapper);

    [HttpPut("{boardId:guid}/lanes/order")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> ReorderLanesAsync(string key, Guid boardId, OrderRequest r, CancellationToken ct)
        => (await sender.Send(new ReorderLanesCommand(new ReorderLanesInput(UserId, key, boardId, r.Ids)), ct)).ToActionResult(errorMapper);

    /// <summary>Deletes a lane; its cards go to the default lane. 409 for the default lane.</summary>
    [HttpDelete("{boardId:guid}/lanes/{laneId:guid}")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> DeleteLaneAsync(string key, Guid boardId, Guid laneId, CancellationToken ct)
        => (await sender.Send(new DeleteLaneCommand(new DeleteLaneInput(UserId, key, boardId, laneId)), ct)).ToActionResult(errorMapper);

    /// <summary>
    /// Puts a card in a leaf and lane; a leaf with another state moves the item through its workflow. afterItemId /
    /// beforeItemId set its rank in the same call.
    /// </summary>
    [HttpPost("{boardId:guid}/move")]
    [ProducesEnvelope<BoardCardDto>]
    public async Task<IActionResult> MoveCardAsync(string key, Guid boardId, MoveCardRequest r, CancellationToken ct)
        => (await sender.Send(new MoveCardCommand(new MoveCardInput(
            UserId, key, boardId, r.ItemId, r.Version, r.ColumnId, r.LaneId, r.Reason, r.AfterItemId, r.BeforeItemId)), ct)).ToActionResult(errorMapper);
}
