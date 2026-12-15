using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Passkeys.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.FinishRegistration;

public sealed class FinishPasskeyRegistrationCommandHandler(IUnitOfWorkFactory factory, IPasskeyService passkeys)
    : CommandHandlerBase<FinishPasskeyRegistrationCommand, PasskeyDto>
{
    protected override async Task<Result<PasskeyDto>> HandleAsync(FinishPasskeyRegistrationCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!Passkey.IsValidName(input.Name))
            return Fail(IdentityErrors.InvalidPasskeyName);

        // The store adds the row and publishes PasskeyAdded.
        var result = await passkeys.FinishRegistrationAsync(input.CeremonyId, input.ResponseJson, input.Name, ct);
        if (result.IsFailure)
            return Fail([.. result.Errors]);

        var passkey = await factory.ExecuteAsync(IdentityModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IPasskeyRepository>().FindByCredentialIdAsync(result.Value!.CredentialId, token), cancellationToken: ct);
        return Ok(PasskeyDto.From(passkey!));
    }
}
