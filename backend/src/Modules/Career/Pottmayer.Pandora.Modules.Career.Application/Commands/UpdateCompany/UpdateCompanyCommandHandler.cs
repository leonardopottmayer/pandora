using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateCompany;

public sealed class UpdateCompanyCommandHandler(IUnitOfWorkFactory factory, NotesPages notesPages, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateCompanyCommand, CompanyDto>
{
    protected override async Task<Result<CompanyDto>> HandleAsync(UpdateCompanyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var companies = ctx.AcquireRepository<ICompanyRepository>();
            var company = await companies.FindForUserAsync(input.CompanyId, input.UserId, token);
            if (company is null) return Fail([CareerErrors.CompanyNotFound]);
            if (!await notesPages.CanLinkAsync(input.UserId, input.NotesPageId, company.NotesPageId, token))
                return Fail([CareerErrors.NotesPageNotFound]);

            var updated = company.Update(new CompanyFields(input.Name, input.Website, input.Location, input.NotesPageId), timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await companies.UpdateAsync(company, token);
            return Ok(CompanyDto.From(company));
        }, cancellationToken: ct);
    }
}
