using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetImports;

public sealed class GetImportsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetImportsQuery, IReadOnlyList<ImportDto>>
{
    public const int Take = 30;

    protected override async Task<Result<IReadOnlyList<ImportDto>>> HandleAsync(GetImportsQuery request, CancellationToken ct)
    {
        var imports = await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IImportRepository>().ListForUserAsync(request.Input.UserId, Take, token), cancellationToken: ct);
        return Ok([.. imports.Select(ImportDto.From)]);
    }
}
