using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Services;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Totp.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Mfa.Disable;

/// <summary>
/// Turns two-factor off after the password and a code (or a recovery code). The store removes the credential and
/// the codes, turns <c>mfa_enabled</c> off and publishes <c>MfaDisabled</c> in one transaction.
/// </summary>
public sealed class DisableMfaCommandHandler(IUnitOfWorkFactory factory, IPasswordHasher passwordHasher, ITotpService totp)
    : CommandHandlerBase<DisableMfaCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DisableMfaCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var user = await factory.ExecuteAsync(IdentityModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IUserRepository>().GetByIdAsync(input.UserId, token), cancellationToken: ct);
        if (user is null || !user.MfaEnabled)
            return Fail(IdentityErrors.MfaNotEnabled);
        // Wrong password is reported as invalid credentials (no enumeration).
        if (!user.VerifyPassword(input.Password, passwordHasher))
            return Fail(IdentityErrors.InvalidCredentials);

        var verified = await totp.VerifyAsync(user.Id.ToString(), input.Code, ct);
        if (verified.IsFailure)
            return Fail(MfaCodeVerifier.ToIdentityErrors(verified.Errors));

        await totp.DisableAsync(user.Id.ToString(), ct);
        return Ok(true);
    }
}
