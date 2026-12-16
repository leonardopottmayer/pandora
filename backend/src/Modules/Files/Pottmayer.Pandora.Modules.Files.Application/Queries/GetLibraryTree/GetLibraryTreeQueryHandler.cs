using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryTree;

public sealed class GetLibraryTreeQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetLibraryTreeQuery, LibraryTreeDto>
{
    protected override async Task<Result<LibraryTreeDto>> HandleAsync(GetLibraryTreeQuery request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var tree = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, token) =>
        {
            var folders = await ctx.AcquireRepository<ILibraryFolderRepository>().GetForUserAsync(userId, token);
            var counts = await ctx.AcquireRepository<ILibraryFileRepository>().CountByFolderAsync(userId, token);
            return new LibraryTreeDto(
                [.. folders.Select(f => LibraryFolderDto.From(f, counts.GetValueOrDefault(f.Id)))],
                counts.GetValueOrDefault(Guid.Empty),
                counts.Values.Sum());
        }, cancellationToken: ct);
        return Ok(tree);
    }
}
