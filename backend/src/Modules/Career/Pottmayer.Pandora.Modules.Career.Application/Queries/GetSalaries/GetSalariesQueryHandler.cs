using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetSalaries;

public sealed class GetSalariesQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetSalariesQuery, IReadOnlyList<SalaryDto>>
{
    protected override async Task<Result<IReadOnlyList<SalaryDto>>> HandleAsync(GetSalariesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var salaries = await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ISalaryRepository>().ListForUserAsync(input.UserId, input.PositionId, token), cancellationToken: ct);
        return Ok([.. salaries.Select(SalaryDto.From)]);
    }
}
