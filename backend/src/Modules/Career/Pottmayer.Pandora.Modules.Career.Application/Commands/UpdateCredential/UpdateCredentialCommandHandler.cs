using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateCredential;

public sealed class UpdateCredentialCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateCredentialCommand, CredentialDto>
{
    protected override async Task<Result<CredentialDto>> HandleAsync(UpdateCredentialCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var credentials = ctx.AcquireRepository<ICredentialRepository>();
            var credential = await credentials.FindForUserAsync(input.CredentialId, input.UserId, token);
            if (credential is null) return Fail([CareerErrors.CredentialNotFound]);
            var updated = credential.Update(new CredentialFields(input.Kind, input.Title, input.Institution, input.Level, input.StartDate, input.EndDate, input.Url, input.Details), timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await credentials.UpdateAsync(credential, token);
            return Ok(CredentialDto.From(credential));
        }, cancellationToken: ct);
    }
}
