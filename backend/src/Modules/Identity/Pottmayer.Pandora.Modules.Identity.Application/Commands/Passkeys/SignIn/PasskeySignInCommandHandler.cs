using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Application.Passkeys;
using Pottmayer.Pandora.Modules.Identity.Application.Services;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Identity.Abstractions.Services;
using Pottmayer.Tars.Security.Identity.Abstractions.Token;
using Pottmayer.Tars.Security.Passkeys.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.SignIn;

public sealed class PasskeySignInCommandHandler(IUnitOfWorkFactory factory, IPasskeyService passkeys, ITokenIssuer tokenIssuer, IRefreshTokenService refreshTokenService, TimeProvider timeProvider)
    : CommandHandlerBase<PasskeySignInCommand, TokenDto>
{
    // A passkey is two factors (the device and its biometric or PIN): no MFA challenge follows.
    protected override async Task<Result<TokenDto>> HandleAsync(PasskeySignInCommand request, CancellationToken ct)
    {
        var input = request.Input;

        // Every refusal of the passkey itself reads the same, so a response does not say which accounts exist.
        var signIn = await passkeys.FinishSignInAsync(input.CeremonyId, input.ResponseJson, ct);
        if (signIn.IsFailure || PasskeyHandles.UserIdOf(signIn.Value!.UserHandle) is not { } userId)
            return Fail(IdentityErrors.InvalidCredentials);

        var authenticated = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var users = ctx.AcquireRepository<IUserRepository>();
            var user = await users.GetByIdAsync(userId, token);
            if (user is null)
                return Result<Guid>.Failure([IdentityErrors.InvalidCredentials]);
            if (!user.CanAuthenticate)
                return Result<Guid>.Failure([IdentityErrors.AccountNotActive]);
            if (user.IsAwaitingApproval)
                return Result<Guid>.Failure([IdentityErrors.PendingApproval]);

            user.RecordSuccessfulSignIn(timeProvider);
            await users.UpdateAsync(user, token);
            return Result<Guid>.Success(user.Id);
        }, cancellationToken: ct);

        if (authenticated.IsFailure)
            return Fail([.. authenticated.Errors]);

        var authResult = TokenMapper.ToAuthResult(authenticated.Value);
        var accessToken = await tokenIssuer.IssueAsync(authResult, ct);
        var refresh = await refreshTokenService.IssueAsync(authResult.Subject, authResult.Claims, null, ct);

        return Ok(new TokenDto(
            AccessToken: accessToken.AccessToken,
            AccessTokenExpiresAt: accessToken.ExpiresAt,
            RefreshToken: refresh.OpaqueToken,
            RefreshTokenExpiresAt: refresh.ExpiresAt));
    }
}
