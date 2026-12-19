using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateCredential;

public sealed class CreateCredentialCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateCredentialCommand, CredentialDto>
{
    protected override async Task<Result<CredentialDto>> HandleAsync(CreateCredentialCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var credential = Credential.Create(input.UserId, new CredentialFields(input.Kind, input.Title, input.Institution, input.Level, input.StartDate, input.EndDate, input.Url, input.Details), timeProvider);
        if (credential.IsFailure) return Fail([.. credential.Errors]);
        await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ICredentialRepository>().AddAsync(credential.Value!, token), cancellationToken: ct);
        return Ok(CredentialDto.From(credential.Value!));
    }
}
