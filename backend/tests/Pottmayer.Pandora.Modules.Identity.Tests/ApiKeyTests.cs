using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Identity.Tests;

public sealed class ApiKeyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    private static ApiKey NewKey(string access = ApiKeyAccess.Listed, string[]? permissions = null, DateTimeOffset? expiresAt = null) =>
        ApiKey.Create(Guid.NewGuid(), " Agent ", ApiKeyKind.Agent, "hash", "pdk_abcd…wxyz", access,
            permissions ?? ["notes.pages.read", "notes.pages.read", "finances.cards.read"], expiresAt, Now);

    [Fact]
    public void A_listed_key_keeps_its_permissions_once_and_sorted()
    {
        var key = NewKey();

        Assert.Equal("Agent", key.Name);
        Assert.Equal(["finances.cards.read", "notes.pages.read"], key.Permissions);
    }

    [Fact]
    public void A_full_key_keeps_no_list_since_it_follows_its_owner()
    {
        Assert.Empty(NewKey(ApiKeyAccess.Full).Permissions);
    }

    [Fact]
    public void A_key_stops_being_usable_when_it_expires_or_is_revoked()
    {
        var expiring = NewKey(expiresAt: Now.AddDays(1));
        Assert.True(expiring.IsUsableAt(Now));
        Assert.False(expiring.IsUsableAt(Now.AddDays(1)));

        var revoked = NewKey();
        revoked.Revoke(Now);
        Assert.False(revoked.IsUsableAt(Now));
    }

    [Fact]
    public void Last_use_is_written_at_most_every_five_minutes()
    {
        var key = NewKey();

        Assert.True(key.Touch(Now));
        Assert.False(key.Touch(Now.AddMinutes(4)));
        Assert.True(key.Touch(Now.AddMinutes(5)));
    }
}
