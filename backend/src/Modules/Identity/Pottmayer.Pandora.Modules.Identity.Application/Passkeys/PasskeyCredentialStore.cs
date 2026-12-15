using System.Globalization;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Contracts.IntegrationEvents;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Messaging.Abstractions;
using Pottmayer.Tars.Security.Passkeys.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Passkeys;

/// <summary>The user handle Tars sees is the user id's 16 bytes.</summary>
public static class PasskeyHandles
{
    public static byte[] Of(Guid userId) => userId.ToByteArray();

    public static Guid? UserIdOf(byte[] handle) => handle.Length == 16 ? new Guid(handle) : null;
}

/// <summary>
/// Tars' credential store over <c>idt012_passkey</c>. Adding a passkey publishes <see cref="PasskeyAdded"/> in the
/// same transaction, so the security e-mail can't be lost.
/// </summary>
public sealed class PasskeyCredentialStore(IUnitOfWorkFactory factory, IIntegrationEventBus integrationEventBus)
    : IPasskeyCredentialStore
{
    public Task<StoredPasskey?> FindAsync(byte[] credentialId, CancellationToken ct = default)
        => factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var passkey = await ctx.AcquireRepository<IPasskeyRepository>().FindByCredentialIdAsync(credentialId, token);
            return passkey is null ? null : ToStored(passkey);
        }, cancellationToken: ct);

    public Task<IReadOnlyList<StoredPasskey>> ListAsync(byte[] userHandle, CancellationToken ct = default)
        => factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            if (PasskeyHandles.UserIdOf(userHandle) is not { } userId) return (IReadOnlyList<StoredPasskey>)[];
            var passkeys = await ctx.AcquireRepository<IPasskeyRepository>().ListByUserAsync(userId, token);
            return passkeys.Select(ToStored).ToList();
        }, cancellationToken: ct);

    public Task AddAsync(StoredPasskey passkey, CancellationToken ct = default)
        => factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var userId = PasskeyHandles.UserIdOf(passkey.UserHandle)
                ?? throw new InvalidOperationException("A passkey user handle is a user id.");
            var user = await ctx.AcquireRepository<IUserRepository>().GetByIdAsync(userId, token)
                ?? throw new InvalidOperationException("The passkey's user does not exist.");

            await ctx.AcquireRepository<IPasskeyRepository>().AddAsync(Passkey.Register(
                userId, passkey.CredentialId, passkey.PublicKey, passkey.SignCount, passkey.Aaguid, passkey.Transports,
                passkey.BackupEligible, passkey.BackedUp, passkey.Name, passkey.CreatedAt), token);

            await integrationEventBus.PublishAsync(new PasskeyAdded(
                EventId: Guid.CreateVersion7(),
                OccurredAt: passkey.CreatedAt,
                UserId: userId,
                Email: user.Email.Value,
                Locale: CultureInfo.CurrentUICulture.Name,
                PasskeyName: passkey.Name.Trim()), token);
        }, cancellationToken: ct);

    public Task RecordUseAsync(byte[] credentialId, uint signCount, bool backedUp, DateTimeOffset usedAt, CancellationToken ct = default)
        => factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var passkeys = ctx.AcquireRepository<IPasskeyRepository>();
            var passkey = await passkeys.FindByCredentialIdAsync(credentialId, token);
            if (passkey is null) return;
            passkey.RecordUse(signCount, backedUp, usedAt);
            await passkeys.UpdateAsync(passkey, token);
        }, cancellationToken: ct);

    private static StoredPasskey ToStored(Passkey p) => new(
        p.CredentialId, PasskeyHandles.Of(p.UserId), p.PublicKey, (uint)p.SignCount, p.TransportList, p.Aaguid,
        p.BackupEligible, p.BackedUp, p.Name, p.CreatedAt, p.LastUsedAt);
}
