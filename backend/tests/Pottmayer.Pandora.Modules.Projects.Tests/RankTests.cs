using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

public sealed class RankTests
{
    private static void AssertBetween(string? before, string? after, string rank)
    {
        Assert.True(Rank.IsValid(rank), rank);
        Assert.False(rank.EndsWith('0'), rank);
        if (before is not null) Assert.True(string.CompareOrdinal(before, rank) < 0, $"{before} < {rank}");
        if (after is not null) Assert.True(string.CompareOrdinal(rank, after) < 0, $"{rank} < {after}");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("i", null)]
    [InlineData("z", null)]
    [InlineData("zzz", null)]
    [InlineData(null, "i")]
    [InlineData(null, "1")]
    [InlineData(null, "0001")]
    [InlineData("a", "b")]
    [InlineData("a", "c")]
    [InlineData("a", "a1")]
    [InlineData("az", "b")]
    [InlineData("000009", "000010")]
    [InlineData("000001", "000002")]
    [InlineData("00001", "000011")]
    public void Between_is_strictly_between_and_never_ends_with_zero(string? before, string? after) =>
        AssertBetween(before, after, Rank.Between(before, after));

    [Fact]
    public void Appending_keeps_going_up()
    {
        string? last = null;
        for (var i = 0; i < 200; i++)
        {
            var next = Rank.Between(last, null);
            AssertBetween(last, null, next);
            last = next;
        }
    }

    [Fact]
    public void Many_inserts_between_the_same_neighbours_stay_ordered_and_short()
    {
        // Always right after "a": each new key goes between "a" and the one made before it.
        const string low = "a";
        var high = "b";
        var made = new List<string>();
        for (var i = 0; i < 100; i++)
        {
            high = Rank.Between(low, high);
            made.Add(high);
        }

        Assert.Equal(made.OrderByDescending(k => k, StringComparer.Ordinal), made);
        Assert.All(made, k => AssertBetween(low, "b", k));
        Assert.True(made[^1].Length <= 30, made[^1]);

        // Alternating sides between two fixed keys stays short too.
        var (left, right) = ("a", "b");
        for (var i = 0; i < 100; i++)
        {
            var mid = Rank.Between(left, right);
            AssertBetween(left, right, mid);
            if (i % 2 == 0) left = mid;
            else right = mid;
        }
        Assert.True(left.Length <= 30 && right.Length <= 30);
    }

    [Theory]
    [InlineData("b", "a")]
    [InlineData("a", "a")]
    [InlineData("", null)]
    [InlineData("A", null)]
    [InlineData("a-b", null)]
    [InlineData(null, "000")]
    [InlineData("1", "100")]
    public void Between_refuses_invalid_input(string? before, string? after) =>
        Assert.Throws<ArgumentException>(() => Rank.Between(before, after));
}
