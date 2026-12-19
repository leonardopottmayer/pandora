using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateCompany;

public sealed class CreateCompanyCommandHandler(IUnitOfWorkFactory factory, NotesPages notesPages, TimeProvider timeProvider)
    : CommandHandlerBase<CreateCompanyCommand, CompanyDto>
{
    protected override async Task<Result<CompanyDto>> HandleAsync(CreateCompanyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!await notesPages.CanLinkAsync(input.UserId, input.NotesPageId, null, ct)) return Fail([CareerErrors.NotesPageNotFound]);

        var company = Company.Create(input.UserId, new CompanyFields(input.Name, input.Website, input.Location, input.NotesPageId), timeProvider);
        if (company.IsFailure) return Fail([.. company.Errors]);
        await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ICompanyRepository>().AddAsync(company.Value!, token), cancellationToken: ct);
        return Ok(CompanyDto.From(company.Value!));
    }
}
