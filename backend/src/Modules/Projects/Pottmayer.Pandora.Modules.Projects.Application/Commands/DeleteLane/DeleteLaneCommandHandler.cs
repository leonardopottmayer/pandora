using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteLane;

public sealed class DeleteLaneCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteLaneCommand, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(DeleteLaneCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await BoardEditor.RequireBoardAsync(ctx, input.Key, input.UserId, input.BoardId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<BoardDto>.Failure([.. loaded.Errors]);
            var (project, board) = loaded.Value;
            if (board.RemoveLane(input.LaneId) is { } error) return Result<BoardDto>.Failure([error]);

            // Moved before the lane's row goes, so its cards keep their columns instead of cascading away.
            await ctx.AcquireRepository<IBoardRepository>().MoveLaneItemsAsync(input.LaneId, board.DefaultLane.Id, token);
            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            return Result<BoardDto>.Success(await BoardEditor.ToDtoAsync(ctx, project, board, types, input.UserId, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
