using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AddLane;

public sealed class AddLaneCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<AddLaneCommand, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(AddLaneCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, (ctx, token) =>
            BoardEditor.EditAsync(ctx, input.Key, input.UserId, input.BoardId, (board, types) =>
                board.AddLane(input.Name) is { IsFailure: true } added ? added.Errors.First() : null, token), cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
