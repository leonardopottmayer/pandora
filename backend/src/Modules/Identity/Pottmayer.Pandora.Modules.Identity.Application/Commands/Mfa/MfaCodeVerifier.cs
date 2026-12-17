using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Security.Totp.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Mfa;

/// <summary>Turns the Tars TOTP errors into Identity's, which the API and the web already know.</summary>
internal static class MfaCodeVerifier
{
    public static Error[] ToIdentityErrors(IEnumerable<Error> errors) => errors.Select(e => e.Code switch
    {
        var c when c == TotpErrors.InvalidCode.Code => IdentityErrors.InvalidMfaCode,
        var c when c == TotpErrors.NotEnabled.Code => IdentityErrors.MfaNotEnabled,
        var c when c == TotpErrors.AlreadyEnabled.Code => IdentityErrors.MfaAlreadyEnabled,
        _ => e
    }).ToArray();
}
