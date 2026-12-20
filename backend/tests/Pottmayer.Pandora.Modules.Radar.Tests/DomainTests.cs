using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Xunit;

namespace Pottmayer.Pandora.Modules.Radar.Tests;

public sealed class DomainTests
{
    private static readonly TimeProvider Clock = TimeProvider.System;

    [Theory]
    [InlineData("https://www.Example.com/post/?utm_source=x&id=7&fbclid=abc#top", "https://example.com/post?id=7")]
    [InlineData("https://youtu.be/abc123", "https://youtube.com/watch?v=abc123")]
    [InlineData("https://m.youtube.com/watch?v=abc123&feature=share", "https://youtube.com/watch?v=abc123")]
    [InlineData("https://medium.com/@a/post-1?source=rss------dotnet-5", "https://medium.com/@a/post-1")]
    public void The_same_post_from_two_feeds_has_one_url(string url, string expected)
    {
        Assert.Equal(expected, CanonicalUrl.Normalize(url));
        Assert.Equal(64, CanonicalUrl.Hash(expected).Length);
    }

    [Fact]
    public void The_cheap_filter_says_why_it_stops_an_item()
    {
        var filters = new SourceFilters(NoShorts: true, NoLives: true, MinDurationSeconds: 120, MaxDurationSeconds: 3600, Languages: ["pt"]);

        Assert.Equal("short", CheapFilter.Reason(new ItemExtra(IsShort: true), "x", filters, []));
        Assert.Equal("live", CheapFilter.Reason(new ItemExtra(IsLive: true), "x", filters, []));
        Assert.Equal("too-short", CheapFilter.Reason(new ItemExtra(DurationSeconds: 60), "x", filters, []));
        Assert.Equal("too-long", CheapFilter.Reason(new ItemExtra(DurationSeconds: 7200), "x", filters, []));
        Assert.Equal("language", CheapFilter.Reason(new ItemExtra(Language: "en-US"), "x", filters, []));
        Assert.Null(CheapFilter.Reason(new ItemExtra(Language: "pt-br"), "x", filters, []));
        Assert.Null(CheapFilter.Reason(ItemExtra.None, "x", filters, []));
        Assert.Equal("blocked:crypto", CheapFilter.Reason(ItemExtra.None, "Top 5 CRYPTO picks", SourceFilters.None, ["crypto"]));
    }

    [Fact]
    public void A_source_pauses_after_five_failures_and_resuming_clears_them()
    {
        var source = Source.Create(Guid.NewGuid(), Guid.NewGuid(), "rss", "Blog", null, new Dictionary<string, string>(), null,
            SourceDelivery.Digest, 60, Clock).Value!;
        var now = DateTimeOffset.UtcNow;

        for (var i = 0; i < 4; i++) source.RecordFailure("404", now);
        Assert.Equal(FetchStatus.Failing, source.Status);
        Assert.True(source.IsDue(now.AddHours(1)));

        source.RecordFailure("404", now);
        Assert.Equal(FetchStatus.Paused, source.Status);
        Assert.False(source.IsDue(now.AddDays(1)));

        source.Update(source.RadarId, "Blog", SourceFilters.None, SourceDelivery.Digest, 60, paused: false, Clock);
        Assert.Equal(FetchStatus.Active, source.Status);
        Assert.Equal(0, source.FailureCount);
    }

    [Fact]
    public void A_source_needs_an_interval_of_15_minutes_and_a_known_delivery()
    {
        Assert.True(Source.Create(Guid.NewGuid(), Guid.NewGuid(), "rss", "Blog", null, new Dictionary<string, string>(), null, "digest", 10, Clock).IsFailure);
        Assert.True(Source.Create(Guid.NewGuid(), Guid.NewGuid(), "rss", "Blog", null, new Dictionary<string, string>(), null, "email", 60, Clock).IsFailure);
    }

    [Fact]
    public void A_radar_checks_its_ranges_and_cleans_its_words()
    {
        var settings = RadarSettings.Default("Tech") with { MustHave = [" .NET ", ".net", ""], Blocked = ["crypto"] };
        var radar = UserRadar.Create(Guid.NewGuid(), settings, 0, Clock).Value!;

        Assert.Equal([".NET"], radar.MustHave);
        Assert.True(UserRadar.Create(Guid.NewGuid(), settings with { MinRelevance = 101 }, 0, Clock).IsFailure);
        Assert.True(UserRadar.Create(Guid.NewGuid(), settings with { DigestFrequency = "hourly" }, 0, Clock).IsFailure);
        Assert.True(UserRadar.Create(Guid.NewGuid(), settings with { Name = " " }, 0, Clock).IsFailure);
    }

    [Fact]
    public void Marks_set_and_clear_feedback_saved_and_read()
    {
        var item = RadarItem.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null, false, Clock);

        item.Mark("up", false, true, true, Clock);
        Assert.Equal(("up", true), (item.Feedback, item.Saved));
        Assert.NotNull(item.ReadAt);

        item.Mark(null, true, null, false, Clock);
        Assert.Null(item.Feedback);
        Assert.True(item.Saved);
        Assert.Null(item.ReadAt);
        Assert.True(item.Mark("love", false, null, null, Clock).IsFailure);
    }
}
