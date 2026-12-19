using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Pandora.Shared.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Aggregates;

public sealed class User : AggregateRoot<Guid>, IAuditable
{
    public string Name { get; private set; } = string.Empty;
    public string Username { get; private set; } = string.Empty;
    public Email Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTimeOffset? EmailConfirmedAt { get; private set; }
    public DateTimeOffset? DisabledAt { get; private set; }
    /// <summary>Set when the account was activated while approval was required; cleared on approval.</summary>
    public DateTimeOffset? AwaitingApprovalSince { get; private set; }
    public bool MfaEnabled { get; private set; }
    public DateTimeOffset? LastSignInAt { get; private set; }
    public DateTimeOffset? LastPasswordChangedAt { get; private set; }

    public UserPreferences? Preferences { get; private set; }

    public Guid? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    private User() { }

    public static User Register(
        string name,
        string username,
        Email email,
        string passwordHash,
        TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Name = name.Trim(),
            Username = username.Trim().ToLowerInvariant(),
            Email = email,
            PasswordHash = passwordHash,
            LastPasswordChangedAt = now,
            CreatedAt = now
        };

        return user;
    }

    public bool CanAuthenticate => EmailConfirmedAt is not null && DisabledAt is null;

    /// <summary>
    /// Confirms the user's e-mail (account activation). Idempotent: a second call is a no-op,
    /// so re-using an activation link never moves the confirmation timestamp.
    /// </summary>
    public void ConfirmEmail(TimeProvider timeProvider)
    {
        if (EmailConfirmedAt is not null)
            return;

        EmailConfirmedAt = timeProvider.GetUtcNow();
    }

    public bool VerifyPassword(string plainText, IPasswordHasher hasher)
        => hasher.Verify(plainText, PasswordHash);

    /// <summary>
    /// Replaces the password hash and stamps the change. Shared by the reset (forgot) and
    /// change (authenticated) flows; the caller is responsible for any prior verification.
    /// </summary>
    public void ChangePassword(string newPasswordHash, TimeProvider timeProvider)
    {
        PasswordHash = newPasswordHash;
        LastPasswordChangedAt = timeProvider.GetUtcNow();
    }

    public bool IsAwaitingApproval => AwaitingApprovalSince is not null;

    /// <summary>Holds sign-in until an administrator approves the account. Idempotent.</summary>
    public void AwaitApproval(TimeProvider timeProvider) => AwaitingApprovalSince ??= timeProvider.GetUtcNow();

    /// <summary>Lets an account waiting for approval sign in.</summary>
    public void Approve() => AwaitingApprovalSince = null;

    /// <summary>Blocks sign-in and refresh (an administrator's decision). Idempotent.</summary>
    public void Disable(TimeProvider timeProvider) => DisabledAt ??= timeProvider.GetUtcNow();

    /// <summary>Lets a disabled account sign in again.</summary>
    public void Enable() => DisabledAt = null;

    public void RecordSuccessfulSignIn(TimeProvider timeProvider)
        => LastSignInAt = timeProvider.GetUtcNow();

    /// <summary>Turns MFA on. Called after a TOTP enrollment is confirmed by a valid code.</summary>
    public void EnableMfa() => MfaEnabled = true;

    /// <summary>Turns MFA off. The caller is responsible for removing the credential and recovery codes.</summary>
    public void DisableMfa() => MfaEnabled = false;

    public void UpdatePreferences(
        AppTheme theme, AppLanguage language,
        string timeZone, DayOfWeek weekStartsOn,
        AppPalette palette, string? accentColor, string[]? mobileShortcuts)
    {
        if (Preferences is null)
            Preferences = UserPreferences.Create(theme, language, timeZone, weekStartsOn, palette, accentColor, mobileShortcuts);
        else
            Preferences.Update(theme, language, timeZone, weekStartsOn, palette, accentColor, mobileShortcuts);
    }
}
