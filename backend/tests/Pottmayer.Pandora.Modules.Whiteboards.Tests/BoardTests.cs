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

    /// <summary>A PNG's first 24 bytes: the signature, then the IHDR chunk with its width and height.</summary>
    internal static byte[] Png(int width, int height, int extra = 0)
    {
        var bytes = new byte[24 + extra];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52 }.CopyTo(bytes, 0);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(16), width);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(20), height);
        return bytes;
    }

    [Fact]
    public void A_picture_file_is_a_png_of_at_most_2048_px_and_5_mb()
    {
        Assert.True(BoardPicture.IsValidFile(Png(2048, 1000)));
        Assert.False(BoardPicture.IsValidFile(Png(2049, 1000)));
        Assert.False(BoardPicture.IsValidFile(Png(100, 0)));
        Assert.False(BoardPicture.IsValidFile(Png(100, 100, extra: (int)BoardPicture.MaxBytes)));
        var jpeg = Png(100, 100);
        jpeg[0] = 0xFF;
        Assert.False(BoardPicture.IsValidFile(jpeg));
    }

    [Fact]
    public void A_frame_is_cut_out_of_the_picture_by_its_board_area()
    {
        // The picture covers x -100..300, y 0..200 at 2 pixels a unit.
        var picture = BoardPicture.Create(Guid.NewGuid(), "Database", "k", 1, -100, 0, 400, 200, Clock).Value!;

        Assert.Equal((200, 20, 100, 60), picture.PixelsOf(0, 10, 50, 30, 800, 400));
        Assert.Equal((0, 0, 20, 400), picture.PixelsOf(-200, -50, 110, 500, 800, 400));
        Assert.Null(picture.PixelsOf(400, 0, 10, 10, 800, 400));
    }
}
