using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetCompanies;

public sealed class GetCompaniesQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetCompaniesQuery, IReadOnlyList<CompanyDto>>
{
    protected override async Task<Result<IReadOnlyList<CompanyDto>>> HandleAsync(GetCompaniesQuery request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var companies = await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ICompanyRepository>().ListForUserAsync(userId, token), cancellationToken: ct);
        return Ok([.. companies.Select(CompanyDto.From)]);
    }
}
