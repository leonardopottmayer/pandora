using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateBoard;

public sealed class UpdateBoardCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<UpdateBoardCommand, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(UpdateBoardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await BoardEditor.RequireBoardAsync(ctx, input.Key, input.UserId, input.BoardId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<BoardDto>.Failure([.. loaded.Errors]);
            var (project, board) = loaded.Value;
            var fields = await ctx.AcquireRepository<ICustomFieldRepository>().ListForProjectAsync(project.Id, token);
            if (board.Edit(input.Name, input.CardFields, [.. fields.Select(f => f.Id)]) is { } error) return Result<BoardDto>.Failure([error]);

            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            return Result<BoardDto>.Success(await BoardEditor.ToDtoAsync(ctx, project, board, types, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
