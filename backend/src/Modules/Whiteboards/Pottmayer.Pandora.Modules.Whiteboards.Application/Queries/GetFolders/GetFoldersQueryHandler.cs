using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetFolders;

public sealed class GetFoldersQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetFoldersQuery, IReadOnlyList<FolderDto>>
{
    protected override async Task<Result<IReadOnlyList<FolderDto>>> HandleAsync(GetFoldersQuery request, CancellationToken ct)
    {
        var folders = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IFolderRepository>().ListForUserAsync(request.Input.UserId, token), cancellationToken: ct);
        return Ok([.. folders.Select(FolderDto.From)]);
    }
}
