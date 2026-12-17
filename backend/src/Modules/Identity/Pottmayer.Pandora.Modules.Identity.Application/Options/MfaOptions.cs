namespace Pottmayer.Pandora.Modules.Identity.Application.Options;

/// <summary>
/// MFA settings (bound from the <c>Pandora:Identity:Mfa</c> section). The same section also feeds the Tars TOTP
/// options: <c>Issuer</c> (the <c>otpauth://</c> issuer) and <c>RecoveryCodeCount</c>.
/// </summary>
public sealed class MfaOptions
{
    public const string SectionName = "Pandora:Identity:Mfa";

    /// <summary>How long an MFA challenge ticket stays valid after a password sign-in.</summary>
    public TimeSpan ChallengeLifetime { get; set; } = TimeSpan.FromMinutes(5);
}
