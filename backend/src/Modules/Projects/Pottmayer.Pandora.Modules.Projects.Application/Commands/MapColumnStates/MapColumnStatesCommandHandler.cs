using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.MapColumnStates;

public sealed class MapColumnStatesCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<MapColumnStatesCommand, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(MapColumnStatesCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, (ctx, token) =>
            BoardEditor.EditAsync(ctx, input.Key, input.UserId, input.BoardId, (board, types) =>
                board.MapStates(input.ColumnId, [.. input.Mappings.Select(m => (m.ItemTypeId, m.StateId))], [.. types.Where(t => t.BacklogLevelId == board.BacklogLevelId)]), token), cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
