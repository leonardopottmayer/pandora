using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetCatalog;

public sealed class GetCatalogQueryHandler(StudyCatalog catalog) : QueryHandlerBase<GetCatalogQuery, CatalogDto>
{
    protected override Task<Result<CatalogDto>> HandleAsync(GetCatalogQuery request, CancellationToken ct) =>
        Task.FromResult(Ok(new CatalogDto(
            [.. catalog.Schedulers.Select(s => s.Key)],
            [.. catalog.Kinds.Select(k => new CatalogKindDto(k.Key, k.DefaultGrader))],
            [.. catalog.Graders.Select(g => g.Key)])));
}
