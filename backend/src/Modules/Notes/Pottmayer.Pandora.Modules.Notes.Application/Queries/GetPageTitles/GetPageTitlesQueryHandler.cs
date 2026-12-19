using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.GetPageTitles;

public sealed class GetPageTitlesQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetPageTitlesQuery, IReadOnlyDictionary<Guid, string>>
{
    protected override async Task<Result<IReadOnlyDictionary<Guid, string>>> HandleAsync(GetPageTitlesQuery request, CancellationToken ct)
    {
        if (request.Input.PageIds.Count == 0) return Ok(new Dictionary<Guid, string>());

        return Ok(await factory.ExecuteAsync(NotesModule.DatabaseKey, async (ctx, token) =>
        {
            var pages = await ctx.AcquireRepository<IPageRepository>().GetByIdsForUserAsync(request.Input.PageIds, request.Input.UserId, token);
            IReadOnlyDictionary<Guid, string> titles = pages.ToDictionary(p => p.Id, p => p.Title);
            return titles;
        }, cancellationToken: ct));
    }
}
