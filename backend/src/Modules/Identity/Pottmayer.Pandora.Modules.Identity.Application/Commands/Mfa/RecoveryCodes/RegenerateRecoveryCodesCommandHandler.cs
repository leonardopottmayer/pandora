using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Services;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Totp.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Mfa.RecoveryCodes;

public sealed class RegenerateRecoveryCodesCommandHandler(
    IUnitOfWorkFactory factory, IPasswordHasher passwordHasher, ITotpService totp)
    : CommandHandlerBase<RegenerateRecoveryCodesCommand, RecoveryCodesDto>
{
    protected override async Task<Result<RecoveryCodesDto>> HandleAsync(
        RegenerateRecoveryCodesCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var user = await factory.ExecuteAsync(IdentityModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IUserRepository>().GetByIdAsync(input.UserId, token), cancellationToken: ct);
        if (user is null || !user.MfaEnabled)
            return Fail(IdentityErrors.MfaNotEnabled);
        if (!user.VerifyPassword(input.Password, passwordHasher))
            return Fail(IdentityErrors.InvalidCredentials);

        var verified = await totp.VerifyAsync(user.Id.ToString(), input.Code, ct);
        if (verified.IsFailure)
            return Fail(MfaCodeVerifier.ToIdentityErrors(verified.Errors));

        var codes = await totp.RegenerateRecoveryCodesAsync(user.Id.ToString(), ct);
        return codes.IsSuccess
            ? Ok(new RecoveryCodesDto(codes.Value))
            : Fail(MfaCodeVerifier.ToIdentityErrors(codes.Errors));
    }
}
