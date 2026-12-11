using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPackTemplates;

public sealed class GetPackTemplatesQueryHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : QueryHandlerBase<GetPackTemplatesQuery, IReadOnlyList<PackTemplateDto>>
{
    protected override async Task<Result<IReadOnlyList<PackTemplateDto>>> HandleAsync(GetPackTemplatesQuery request, CancellationToken ct)
    {
        var templates = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var packs = ctx.AcquireRepository<IPackRepository>();
            var found = new List<PackTemplateDto>();
            // ponytail: one query per usable pack; a single join if packs ever number in the hundreds.
            foreach (var pack in await packs.ListUsableAsync(request.Input.UserId, timeProvider.GetUtcNow(), token))
                found.AddRange((await packs.ListItemsAsync(pack.Id, PackItemKind.Template, token)).Select(i => PackTemplateDto.From(pack, i)));
            return found;
        }, cancellationToken: ct);
        return Ok(templates);
    }
}
