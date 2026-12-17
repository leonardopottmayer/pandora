using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Totp.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Mfa.Enable;

/// <summary>
/// Confirms the pending setup with a code from the app. The store turns <c>mfa_enabled</c> on and publishes
/// <c>MfaEnabled</c> with the confirmation; the recovery codes are returned once, in plaintext.
/// </summary>
public sealed class EnableMfaCommandHandler(IUnitOfWorkFactory factory, ITotpService totp)
    : CommandHandlerBase<EnableMfaCommand, RecoveryCodesDto>
{
    protected override async Task<Result<RecoveryCodesDto>> HandleAsync(EnableMfaCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var user = await factory.ExecuteAsync(IdentityModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IUserRepository>().GetByIdAsync(input.UserId, token), cancellationToken: ct);
        if (user is null)
            return Fail(UserErrors.NotFound);
        if (user.MfaEnabled)
            return Fail(IdentityErrors.MfaAlreadyEnabled);

        var confirmed = await totp.ConfirmEnrollmentAsync(input.UserId.ToString(), input.Code, ct);
        if (confirmed.IsSuccess)
            return Ok(new RecoveryCodesDto(confirmed.Value));

        // Without a pending setup Tars answers "not enabled"; here that means there is nothing to confirm.
        return Fail(confirmed.Errors.Any(e => e.Code == TotpErrors.NotEnabled.Code)
            ? [IdentityErrors.MfaSetupNotFound]
            : MfaCodeVerifier.ToIdentityErrors(confirmed.Errors));
    }
}
