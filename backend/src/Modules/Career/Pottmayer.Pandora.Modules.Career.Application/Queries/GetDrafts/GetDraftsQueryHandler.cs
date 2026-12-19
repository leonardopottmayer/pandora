using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetDrafts;

public sealed class GetDraftsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetDraftsQuery, IReadOnlyList<DraftDto>>
{
    protected override async Task<Result<IReadOnlyList<DraftDto>>> HandleAsync(GetDraftsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var drafts = await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IDraftRepository>().ListForUserAsync(input.UserId, input.ImportId, token), cancellationToken: ct);
        return Ok([.. drafts.Select(DraftDto.From)]);
    }
}
