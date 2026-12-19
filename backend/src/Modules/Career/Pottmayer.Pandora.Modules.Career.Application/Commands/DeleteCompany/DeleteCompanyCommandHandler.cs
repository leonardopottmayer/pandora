using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteCompany;

public sealed class DeleteCompanyCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<DeleteCompanyCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteCompanyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var companies = ctx.AcquireRepository<ICompanyRepository>();
            var company = await companies.FindForUserAsync(input.CompanyId, input.UserId, token);
            if (company is null) return Fail([CareerErrors.CompanyNotFound]);
            if (await ctx.AcquireRepository<IPositionRepository>().AnyForCompanyAsync(company.Id, token))
                return Fail([CareerErrors.CompanyHasPositions]);
            await companies.RemoveAsync(company, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
