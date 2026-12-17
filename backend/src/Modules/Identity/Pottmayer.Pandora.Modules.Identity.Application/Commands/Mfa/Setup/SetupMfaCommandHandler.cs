using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Totp.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Mfa.Setup;

public sealed class SetupMfaCommandHandler(IUnitOfWorkFactory factory, ITotpService totp)
    : CommandHandlerBase<SetupMfaCommand, MfaSetupDto>
{
    protected override async Task<Result<MfaSetupDto>> HandleAsync(SetupMfaCommand request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var user = await factory.ExecuteAsync(IdentityModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IUserRepository>().GetByIdAsync(userId, token), cancellationToken: ct);
        if (user is null)
            return Fail(UserErrors.NotFound);

        // A restart replaces any pending setup with a fresh secret.
        var enrollment = await totp.BeginEnrollmentAsync(userId.ToString(), user.Email.Value, ct);
        return enrollment.IsSuccess
            ? Ok(new MfaSetupDto(enrollment.Value.Secret, enrollment.Value.Uri))
            : Fail(MfaCodeVerifier.ToIdentityErrors(enrollment.Errors));
    }
}
