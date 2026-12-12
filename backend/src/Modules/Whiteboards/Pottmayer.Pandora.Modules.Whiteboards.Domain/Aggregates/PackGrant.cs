using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// A user's access to a system pack with access granted (wbd010), keyed by (pack, user). When it expires the user keeps
/// what is already drawn but cannot add more.
/// </summary>
public sealed class PackGrant
{
    public Guid PackId { get; private set; }
    public Guid UserId { get; private set; }
    public PackGrantSource Source { get; private set; } = PackGrantSource.Admin;
    public DateTimeOffset GrantedAt { get; private set; }

    /// <summary>Null: never ends.</summary>
    public DateTimeOffset? ExpiresAt { get; private set; }

    private PackGrant() { }

    public static Result<PackGrant> Create(
        Pack pack, Guid userId, PackGrantSource source, DateTimeOffset? expiresAt, TimeProvider timeProvider)
    {
        if (!pack.IsSystem || pack.Access != PackAccess.Granted) return Result<PackGrant>.Failure([PackErrors.NotGrantable]);
        var now = timeProvider.GetUtcNow();
        if (expiresAt <= now) return Result<PackGrant>.Failure([PackErrors.InvalidGrant]);
        return Result<PackGrant>.Success(new PackGrant
        {
            PackId = pack.Id, UserId = userId, Source = source, GrantedAt = now, ExpiresAt = expiresAt,
        });
    }

    public bool IsActive(DateTimeOffset now) => ExpiresAt is null || ExpiresAt > now;

    /// <summary>A renewal: the grant now ends at <paramref name="expiresAt"/> (null: never).</summary>
    public Error? Renew(PackGrantSource source, DateTimeOffset? expiresAt, TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        if (expiresAt <= now) return PackErrors.InvalidGrant;
        (Source, GrantedAt, ExpiresAt) = (source, now, expiresAt);
        return null;
    }
}
