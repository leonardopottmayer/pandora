using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Errors;

public static class IdentityErrors
{
    public static Error InvalidCredentials =>
        Error.Unauthorized("Identity.InvalidCredentials", "The provided credentials are invalid.");

    public static Error AccountNotActive =>
        Error.Unauthorized("Identity.AccountNotActive", "The account is not active.");

    public static Error PendingApproval =>
        Error.Forbidden("Identity.PendingApproval", "Your account is waiting for an administrator to approve it.");

    public static Error InvalidActivationToken =>
        Error.Validation("Identity.InvalidActivationToken", "The activation token is invalid or has expired.");

    public static Error PasswordRequired =>
        Error.Validation("Identity.PasswordRequired", "Password is required.");

    public static Error WeakPassword =>
        Error.Validation("Identity.WeakPassword", "The password does not meet the required policy.");

    public static Error InvalidPasswordResetToken =>
        Error.Validation("Identity.InvalidPasswordResetToken", "The password reset token is invalid or has expired.");

    public static Error InvalidRefreshToken =>
        Error.Unauthorized("Identity.InvalidRefreshToken", "The refresh token is invalid or expired.");

    public static Error TokenReuseDetected =>
        Error.Unauthorized("Identity.TokenReuseDetected", "Refresh token reuse detected. All sessions have been revoked.");

    public static Error MfaAlreadyEnabled =>
        Error.Validation("Identity.MfaAlreadyEnabled", "MFA is already enabled for this account.");

    public static Error MfaNotEnabled =>
        Error.Validation("Identity.MfaNotEnabled", "MFA is not enabled for this account.");

    public static Error MfaSetupNotFound =>
        Error.Validation("Identity.MfaSetupNotFound", "No pending MFA setup was found. Start the setup again.");

    public static Error InvalidMfaCode =>
        Error.Unauthorized("Identity.InvalidMfaCode", "The provided MFA code is invalid.");

    public static Error InvalidMfaChallenge =>
        Error.Unauthorized("Identity.InvalidMfaChallenge", "The MFA challenge is invalid or has expired.");

    public static Error InvalidDeviceName =>
        Error.Validation("Identity.InvalidDeviceName", "The device name is required and must be at most 100 characters.");

    public static Error InvalidDevicePlatform =>
        Error.Validation("Identity.InvalidDevicePlatform", "The device platform must be one of: windows, linux, macos, android, ios.");

    public static Error InvalidDeviceForm =>
        Error.Validation("Identity.InvalidDeviceForm", "The device form must be one of: desktop, headless, mobile.");

    public static Error InvalidPasskeyName =>
        Error.Validation("Identity.InvalidPasskeyName", "The passkey name is required and must be at most 100 characters.");

    public static Error PasskeyNotFound =>
        Error.NotFound("Identity.PasskeyNotFound", "The passkey was not found.");

    public static Error DeviceNotFound =>
        Error.NotFound("Identity.DeviceNotFound", "The device was not found.");

    public static Error InvalidApiKeyName =>
        Error.Validation("Identity.InvalidApiKeyName", "The key name is required and must be at most 100 characters.");

    public static Error InvalidApiKeyKind =>
        Error.Validation("Identity.InvalidApiKeyKind", "The key kind must be agent or integration.");

    public static Error InvalidApiKeyAccess =>
        Error.Validation("Identity.InvalidApiKeyAccess", "The key access must be full or listed.");

    public static Error ApiKeyWithoutPermissions =>
        Error.Validation("Identity.ApiKeyWithoutPermissions", "A key with listed access needs at least one permission.");

    public static Error ApiKeyPermissionNotHeld =>
        Error.Validation("Identity.ApiKeyPermissionNotHeld", "A key cannot hold a permission you do not have.");

    public static Error ApiKeyExpiryInPast =>
        Error.Validation("Identity.ApiKeyExpiryInPast", "The key's expiry must be in the future.");

    public static Error ApiKeyNotFound =>
        Error.NotFound("Identity.ApiKeyNotFound", "The key was not found.");
}
