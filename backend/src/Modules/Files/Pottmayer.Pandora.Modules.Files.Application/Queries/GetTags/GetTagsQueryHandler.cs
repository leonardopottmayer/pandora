using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Queries.GetTags;

public sealed class GetTagsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetTagsQuery, IReadOnlyList<TagDto>>
{
    protected override async Task<Result<IReadOnlyList<TagDto>>> HandleAsync(GetTagsQuery request, CancellationToken ct)
    {
        var tags = await factory.ExecuteAsync(FilesModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ITagRepository>().GetForUserAsync(request.Input.UserId, token), cancellationToken: ct);
        return Ok([.. tags.Select(TagDto.From)]);
    }
}
