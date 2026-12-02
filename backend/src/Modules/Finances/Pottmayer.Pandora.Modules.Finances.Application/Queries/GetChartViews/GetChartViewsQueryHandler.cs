using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetChartViews;

public sealed class GetChartViewsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetChartViewsQuery, IReadOnlyList<ChartViewDto>>
{
    protected override async Task<Result<IReadOnlyList<ChartViewDto>>> HandleAsync(GetChartViewsQuery request, CancellationToken ct)
    {
        var views = await factory.ExecuteAsync(FinancesModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IChartViewRepository>().GetAllForUserAsync(request.Input.UserId, token),
            cancellationToken: ct);

        return Ok(views.Select(ChartViewDto.From).ToList());
    }
}
