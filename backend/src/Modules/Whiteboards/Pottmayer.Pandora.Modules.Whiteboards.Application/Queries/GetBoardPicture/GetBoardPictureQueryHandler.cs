using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardPicture;

public sealed class GetBoardPictureQueryHandler(
    IUnitOfWorkFactory factory, [FromKeyedServices(WhiteboardsModule.DatabaseKey)] IFileStorage storage)
    : QueryHandlerBase<GetBoardPictureQuery, BoardPictureDto>
{
    protected override async Task<Result<BoardPictureDto>> HandleAsync(GetBoardPictureQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var found = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<BoardPictureDto>.Failure([BoardErrors.NotFound]);
            var picture = await ctx.AcquireRepository<IBoardPictureRepository>().GetByIdAsync(board.Id, token);
            var content = await ctx.AcquireRepository<IBoardContentRepository>().FindByBoardAsync(board.Id, token);
            var file = picture is null ? null : await storage.GetAsync(picture.StorageKey, token);
            if (picture is null || content is null || file is null) return Result<BoardPictureDto>.Failure([BoardErrors.NoPicture]);
            return Result<BoardPictureDto>.Success(new BoardPictureDto(
                file.Content, picture.DocumentVersion, content.Version, picture.TakenAt, picture.X, picture.Y, picture.W, picture.H));
        }, cancellationToken: ct);

        return found.IsFailure ? Fail([.. found.Errors]) : Ok(found.Value!);
    }
}
