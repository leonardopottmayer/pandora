using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveCard;

public sealed class MoveCardCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<MoveCardCommand, BoardCardDto>
{
    protected override async Task<Result<BoardCardDto>> HandleAsync(MoveCardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await BoardEditor.RequireBoardAsync(ctx, input.Key, input.UserId, input.BoardId, ProjectRole.Member, token);
            if (loaded.IsFailure) return Result<BoardCardDto>.Failure([.. loaded.Errors]);
            var (project, board) = loaded.Value;
            var items = ctx.AcquireRepository<IWorkItemRepository>();
            if (await items.FindInProjectAsync(project.Id, input.ItemId, token) is not { } item)
                return Result<BoardCardDto>.Failure([ItemErrors.NotFound]);

            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            var type = types.First(t => t.Id == item.ItemTypeId);
            if (type.BacklogLevelId != board.BacklogLevelId || type.FindState(item.StateId)?.Category == StateCategory.Removed)
                return Result<BoardCardDto>.Failure([BoardErrors.ItemNotOnBoard]);
            if (board.FindColumn(input.ColumnId) is not { } target) return Result<BoardCardDto>.Failure([BoardErrors.ColumnNotFound]);
            if (!board.IsLeaf(target) || target.StateFor(type.Id) is not { } stateId || type.FindState(stateId) is not { } state)
                return Result<BoardCardDto>.Failure([BoardErrors.ColumnNotMapped]);
            BoardLane? lane = null;
            if (input.LaneId is { } laneId && (lane = board.FindLane(laneId)) is null)
                return Result<BoardCardDto>.Failure([BoardErrors.LaneNotFound]);

            string? rank = null;
            if (input.AfterItemId is not null || input.BeforeItemId is not null)
            {
                var after = input.AfterItemId is { } afterId ? await items.FindInProjectAsync(project.Id, afterId, token) : null;
                var before = input.BeforeItemId is { } beforeId ? await items.FindInProjectAsync(project.Id, beforeId, token) : null;
                if ((input.AfterItemId is not null && after is null) || (input.BeforeItemId is not null && before is null))
                    return Result<BoardCardDto>.Failure([ItemErrors.InvalidRankNeighbour]);
                var ranked = await ItemRanking.BetweenAsync(ctx, item, after, before, token);
                if (ranked.IsFailure) return Result<BoardCardDto>.Failure([.. ranked.Errors]);
                rank = ranked.Value;
            }

            var boards = ctx.AcquireRepository<IBoardRepository>();
            var categories = BoardEditor.Categories(types);
            var placed = (await boards.ListItemsAsync(board.Id, token)).FirstOrDefault(p => p.ItemId == item.Id);
            var current = board.PlaceCard(item.ItemTypeId, item.StateId, placed?.ColumnId, categories);
            lane ??= board.PlaceLane(placed?.LaneId);

            if (state.Id != item.StateId)
            {
                if (item.Version != input.Version) return Result<BoardCardDto>.Failure([ItemErrors.Stale]);
                var reason = WorkflowRules.NextReason(item.StateId, state, input.Reason, item.Reason);
                if (WorkflowRules.CheckTransition(type, item.StateId, state, reason) is { } transitionError)
                    return Result<BoardCardDto>.Failure([transitionError]);

                var before = ItemChanges.Snapshot(item, types, null);
                item.MoveToState(state, timeProvider);
                item.SetReason(reason);
                item.BumpVersion();
                await items.UpdateAsync(item, token);
                await AddRevisionAsync(ctx, item, ItemChanges.Diff(before, ItemChanges.Snapshot(item, types, null)), input.UserId, token);
            }
            else if (current.Id != target.Id)
            {
                await AddRevisionAsync(ctx, item, [new FieldChange($"board:{board.Id}", current.Name, target.Name)], input.UserId, token);
            }

            if (rank is not null)
            {
                item.SetRank(rank);
                await items.UpdateAsync(item, token);
            }
            await boards.PlaceAsync(board.Id, item.Id, target.Id, lane.Id, token);
            var children = await boards.ChildStatesAsync([item.Id], token);
            // ponytail: a style rule on changed-since / was-ever does not see this move's own revision (not saved yet).
            var (_, styleColor) = await BoardEditor.QueriesAsync(ctx, project, null, BoardEditor.ReadStyleRules(board), input.UserId, token, item);
            return Result<BoardCardDto>.Success(BoardEditor.Card(
                board, item, BoardItem.Create(board.Id, item.Id, target.Id, lane.Id), categories, children.Select(c => c.Category), project.Key,
                styleColor(item.Id)));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }

    private async Task AddRevisionAsync(
        IDataContext ctx, WorkItem item, IReadOnlyList<FieldChange> changes, Guid userId, CancellationToken ct) =>
        await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(ItemRevision.Create(item.Id, userId, changes, timeProvider), ct);
}
