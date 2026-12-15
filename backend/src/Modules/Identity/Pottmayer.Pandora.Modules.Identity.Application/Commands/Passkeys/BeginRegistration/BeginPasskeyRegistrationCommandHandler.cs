using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Application.Passkeys;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Services;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Passkeys.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.BeginRegistration;

public sealed class BeginPasskeyRegistrationCommandHandler(IUnitOfWorkFactory factory, IPasswordHasher passwordHasher, IPasskeyService passkeys)
    : CommandHandlerBase<BeginPasskeyRegistrationCommand, PasskeyCeremonyDto>
{
    // Adding a passkey adds a way in: it asks the password again, as disabling MFA does.
    protected override async Task<Result<PasskeyCeremonyDto>> HandleAsync(BeginPasskeyRegistrationCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var user = await factory.ExecuteAsync(IdentityModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IUserRepository>().GetByIdAsync(input.UserId, token), cancellationToken: ct);

        if (user is null || !user.VerifyPassword(input.Password, passwordHasher))
            return Fail(IdentityErrors.InvalidCredentials);

        var ceremony = await passkeys.BeginRegistrationAsync(
            new PasskeyUser(PasskeyHandles.Of(user.Id), user.Username, user.Name), ct);
        return Ok(PasskeyCeremonyDto.From(ceremony));
    }
}
