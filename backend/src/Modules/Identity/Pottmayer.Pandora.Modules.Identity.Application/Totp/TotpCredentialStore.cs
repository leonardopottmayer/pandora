using System.Globalization;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Contracts.IntegrationEvents;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Messaging.Abstractions;
using Pottmayer.Tars.Security.Totp.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Totp;

/// <summary>
/// Tars' TOTP store over <c>idt006_mfa_credential</c> and <c>idt007_mfa_recovery_code</c>. Confirming or deleting
/// the credential also turns the user's <c>mfa_enabled</c> on or off and publishes <see cref="MfaEnabled"/> or
/// <see cref="MfaDisabled"/> in the same transaction, so sign-in and the security e-mail follow the credential.
/// </summary>
public sealed class TotpCredentialStore(
    IUnitOfWorkFactory factory, IIntegrationEventBus integrationEventBus, TimeProvider timeProvider)
    : ITotpCredentialStore
{
    public Task<TotpCredential?> FindAsync(string userId, CancellationToken cancellationToken = default)
        => factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var credential = await ctx.AcquireRepository<IMfaCredentialRepository>().FindByUserIdAsync(Guid.Parse(userId), token);
            return credential is null
                ? null
                : new TotpCredential(userId, credential.SecretCipher, credential.ConfirmedAt, credential.LastUsedStep);
        }, cancellationToken: cancellationToken);

    public Task SaveAsync(TotpCredential credential, CancellationToken cancellationToken = default)
        => factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var userId = Guid.Parse(credential.UserId);
            var credentials = ctx.AcquireRepository<IMfaCredentialRepository>();
            var existing = await credentials.FindByUserIdAsync(userId, token);

            // A new secret: a fresh, pending enrollment replaces whatever was there.
            if (existing is null || existing.SecretCipher != credential.ProtectedSecret)
            {
                await credentials.RemoveByUserIdAsync(userId, token);
                await credentials.AddAsync(MfaCredential.Issue(userId, credential.ProtectedSecret, timeProvider.GetUtcNow()), token);
                return;
            }

            if (credential.ConfirmedAt is not { } confirmedAt || existing.IsConfirmed)
                return;

            await credentials.ConfirmAsync(userId, confirmedAt, token);
            var users = ctx.AcquireRepository<IUserRepository>();
            var user = await users.GetByIdAsync(userId, token)
                ?? throw new InvalidOperationException("The credential's user does not exist.");
            user.EnableMfa();
            await users.UpdateAsync(user, token);
            await integrationEventBus.PublishAsync(new MfaEnabled(
                EventId: Guid.CreateVersion7(),
                OccurredAt: confirmedAt,
                UserId: userId,
                Email: user.Email.Value,
                Locale: CultureInfo.CurrentUICulture.Name), token);
        }, cancellationToken: cancellationToken);

    public Task DeleteAsync(string userId, CancellationToken cancellationToken = default)
        => factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var id = Guid.Parse(userId);
            await ctx.AcquireRepository<IMfaCredentialRepository>().RemoveByUserIdAsync(id, token);
            await ctx.AcquireRepository<IMfaRecoveryCodeRepository>().RemoveAllForUserAsync(id, token);

            var users = ctx.AcquireRepository<IUserRepository>();
            var user = await users.GetByIdAsync(id, token);
            if (user is null || !user.MfaEnabled)
                return;
            user.DisableMfa();
            await users.UpdateAsync(user, token);
            await integrationEventBus.PublishAsync(new MfaDisabled(
                EventId: Guid.CreateVersion7(),
                OccurredAt: timeProvider.GetUtcNow(),
                UserId: id,
                Email: user.Email.Value,
                Locale: CultureInfo.CurrentUICulture.Name), token);
        }, cancellationToken: cancellationToken);

    public Task<bool> TryRecordStepAsync(string userId, long step, CancellationToken cancellationToken = default)
        => factory.ExecuteAsync(IdentityModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IMfaCredentialRepository>().TryRecordStepAsync(Guid.Parse(userId), step, token),
            cancellationToken: cancellationToken);

    public Task ReplaceRecoveryCodesAsync(string userId, IReadOnlyList<string> hashes, CancellationToken cancellationToken = default)
        => factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var id = Guid.Parse(userId);
            var now = timeProvider.GetUtcNow();
            var codes = ctx.AcquireRepository<IMfaRecoveryCodeRepository>();
            await codes.RemoveAllForUserAsync(id, token);
            foreach (var hash in hashes)
                await codes.AddAsync(MfaRecoveryCode.Issue(id, hash, now), token);
        }, cancellationToken: cancellationToken);

    public Task<bool> TryConsumeRecoveryCodeAsync(string userId, string hash, DateTimeOffset usedAt, CancellationToken cancellationToken = default)
        => factory.ExecuteAsync(IdentityModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IMfaRecoveryCodeRepository>().TryConsumeAsync(Guid.Parse(userId), hash, usedAt, token),
            cancellationToken: cancellationToken);
}
