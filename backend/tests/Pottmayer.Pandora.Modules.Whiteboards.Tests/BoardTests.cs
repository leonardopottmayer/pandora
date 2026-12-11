using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

public sealed class BoardTests
{
    private static readonly TimeProvider Clock = TimeProvider.System;

    [Theory]
    [InlineData("  Plan  ", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void A_board_name_is_trimmed_and_cannot_be_empty(string name, bool valid)
    {
        var result = Board.Create(Guid.NewGuid(), name, 0, Clock);

        Assert.Equal(valid, result.IsSuccess);
        if (valid) Assert.Equal("Plan", result.Value!.Name);
    }

    [Fact]
    public void A_name_longer_than_100_characters_is_refused_for_boards_and_templates()
    {
        var name = new string('a', 101);

        Assert.False(Board.Create(Guid.NewGuid(), name, 0, Clock).IsSuccess);
        Assert.False(UserTemplate.Create(Guid.NewGuid(), name, "{}", Clock).IsSuccess);
    }

    [Fact]
    public void Archiving_twice_keeps_the_first_time_and_unarchiving_clears_it()
    {
        var board = Board.Create(Guid.NewGuid(), "Plan", 0, Clock).Value!;
        board.SetArchived(true, Clock);
        var first = board.ArchivedAt;

        board.SetArchived(true, Clock);
        Assert.Equal(first, board.ArchivedAt);

        board.SetArchived(false, Clock);
        Assert.Null(board.ArchivedAt);
    }

    [Theory]
    [InlineData(100, 100, true)]
    [InlineData(0, 100, false)]
    [InlineData(100, -1, false)]
    [InlineData(double.NaN, 100, false)]
    [InlineData(double.PositiveInfinity, 100, false)]
    public void A_picture_covers_an_area_with_a_positive_finite_size(double w, double h, bool valid) =>
        Assert.Equal(valid, BoardPicture.Create(Guid.NewGuid(), "Database", "k", 1, 0, 0, w, h, Clock).IsSuccess);

    [Fact]
    public void A_refused_replacement_keeps_the_picture_it_had()
    {
        var picture = BoardPicture.Create(Guid.NewGuid(), "Database", "old", 1, 0, 0, 10, 10, Clock).Value!;

        Assert.NotNull(picture.Replace("Database", "new", 2, 0, 0, 0, 10, Clock));
        Assert.Equal(("old", 1), (picture.StorageKey, picture.DocumentVersion));
    }

    [Fact]
    public void Edits_keep_a_version_every_10_minutes_agents_every_minute_restores_and_names_always()
    {
        var now = DateTimeOffset.UtcNow;

        Assert.True(BoardVersionSource.Edit.ShouldKeep(null, now));
        Assert.False(BoardVersionSource.Edit.ShouldKeep(now.AddMinutes(-9), now));
        Assert.True(BoardVersionSource.Edit.ShouldKeep(now.AddMinutes(-10), now));
        Assert.False(BoardVersionSource.Agent.ShouldKeep(now.AddSeconds(-30), now));
        Assert.True(BoardVersionSource.Agent.ShouldKeep(now.AddMinutes(-1), now));
        Assert.True(BoardVersionSource.Restore.ShouldKeep(now, now));
        Assert.True(BoardVersionSource.Named.ShouldKeep(now, now));
    }
}
