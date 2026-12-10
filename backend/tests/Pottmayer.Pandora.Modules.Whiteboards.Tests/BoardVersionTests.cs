using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>When a save keeps the state it replaces (Whiteboards 2 W8 D1).</summary>
public sealed class BoardVersionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 14, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(BoardVersionSource.Edit, null, true)]
    [InlineData(BoardVersionSource.Edit, 9.9, false)]
    [InlineData(BoardVersionSource.Edit, 10.0, true)]
    [InlineData(BoardVersionSource.Agent, null, true)]
    [InlineData(BoardVersionSource.Agent, 0.5, false)]
    [InlineData(BoardVersionSource.Agent, 1.0, true)]
    [InlineData(BoardVersionSource.Restore, 0.0, true)]
    [InlineData(BoardVersionSource.Named, 0.0, true)]
    public void A_version_is_kept_by_source_and_the_age_of_the_newest(string source, double? minutesAgo, bool kept) =>
        Assert.Equal(kept, BoardVersionSource.ShouldKeep(
            source, minutesAgo is { } m ? Now - TimeSpan.FromMinutes(m) : null, Now));
}
