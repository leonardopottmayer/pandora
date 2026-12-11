using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteBoard;

public sealed class DeleteBoardCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteBoardCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteBoardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await BoardEditor.RequireBoardAsync(ctx, input.Key, input.UserId, input.BoardId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<bool>.Failure([.. loaded.Errors]);
            var board = loaded.Value.Board;
            if (board.IsDefault) return Result<bool>.Failure([BoardErrors.DefaultBoard]);
            if (board.IsSprint) return Result<bool>.Failure([BoardErrors.SprintBoard]);

            await ctx.AcquireRepository<IBoardRepository>().RemoveAsync(board, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
