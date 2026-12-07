using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateColumn;

public sealed class UpdateColumnCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<UpdateColumnCommand, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(UpdateColumnCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, (ctx, token) =>
            BoardEditor.EditAsync(ctx, input.Key, input.UserId, input.BoardId, (board, types) =>
                board.EditColumn(input.ColumnId, input.Name, input.Color, input.WipLimit, input.DefinitionOfDone), token), cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
