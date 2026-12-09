using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetImage;

/// <summary>The image's bytes, or its preview's when <paramref name="Preview"/> (the original when it has none).</summary>
public sealed record GetBoardImageInput(Guid UserId, Guid ImageId, bool Preview);

[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetBoardImageQuery(GetBoardImageInput input) : QueryBase<GetBoardImageInput, BoardImageContentDto>(input);

public sealed class GetBoardImageQueryHandler(
    IUnitOfWorkFactory factory,
    [FromKeyedServices(WhiteboardsModule.DatabaseKey)] IFileStorage fileStorage)
    : QueryHandlerBase<GetBoardImageQuery, BoardImageContentDto>
{
    protected override async Task<Result<BoardImageContentDto>> HandleAsync(GetBoardImageQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var image = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IBoardImageRepository>().FindForUserAsync(input.ImageId, input.UserId, token), cancellationToken: ct);
        if (image is null)
            return Fail(BoardErrors.ImageNotFound);

        var preview = input.Preview && image.PreviewStorageKey is not null;
        var blob = await fileStorage.GetAsync(preview ? image.PreviewStorageKey! : image.StorageKey, ct);
        if (blob is null)
            return Fail(BoardErrors.ImageNotFound);
        return Ok(new BoardImageContentDto(
            preview ? $"{Path.GetFileNameWithoutExtension(image.Name)}.webp" : image.Name, blob.ContentType, blob.Content));
    }
}
