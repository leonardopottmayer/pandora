using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Tests.Fakes;
using Xunit;

namespace Pottmayer.Pandora.Modules.Finances.Tests;

public sealed class CollectionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_trims_name_and_stamps_creation()
    {
        var userId = Guid.NewGuid();

        var collection = Collection.Create(userId, "  Beach 26/27  ", "#0af", new FixedTimeProvider(Now));

        Assert.NotEqual(Guid.Empty, collection.Id);
        Assert.Equal((userId, "Beach 26/27", "#0af", Now), (collection.UserId, collection.Name, collection.Color, collection.CreatedAt));
    }

    [Fact]
    public void Update_changes_name_and_color()
    {
        var collection = Collection.Create(Guid.NewGuid(), "Old", "#000", new FixedTimeProvider(Now));

        collection.Update("  New  ", null);

        Assert.Equal(("New", null), (collection.Name, collection.Color));
    }

    [Fact]
    public void Name_needs_1_to_100_characters()
    {
        Assert.True(Collection.IsValidName(new string('a', 100)));
        Assert.True(Collection.IsValidName($" {new string('a', 100)} "));
        Assert.False(Collection.IsValidName(new string('a', 101)));
        Assert.False(Collection.IsValidName("   "));
        Assert.False(Collection.IsValidName(null));
    }
}
