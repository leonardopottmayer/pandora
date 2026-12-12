using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardImage;

public sealed class GetBoardImageQueryHandler(
    IUnitOfWorkFactory factory, [FromKeyedServices(WhiteboardsModule.DatabaseKey)] IFileStorage storage)
    : QueryHandlerBase<GetBoardImageQuery, BoardImageContentDto>
{
    protected override async Task<Result<BoardImageContentDto>> HandleAsync(GetBoardImageQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var found = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var image = await ctx.AcquireRepository<IBoardImageRepository>().FindForUserAsync(input.ImageId, input.UserId, token);
            if (image is null) return null;
            var preview = input.Preview && image.PreviewStorageKey is not null;
            var file = await storage.GetAsync(preview ? image.PreviewStorageKey! : image.StorageKey, token);
            return file is null
                ? null
                : new BoardImageContentDto(
                    preview ? $"{Path.GetFileNameWithoutExtension(image.Name)}.webp" : image.Name, file.ContentType, file.Content);
        }, cancellationToken: ct);

        return found is null ? Fail([BoardErrors.ImageNotFound]) : Ok(found);
    }
}
