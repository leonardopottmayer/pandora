using Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;
using Pottmayer.Pandora.Modules.Radar.Tests.Fakes;
using Xunit;

namespace Pottmayer.Pandora.Modules.Radar.Tests;

public sealed class FeedParserTests
{
    private static ParsedFeed Parse(string fixture) => FeedParser.Parse(FeedHttp.ParseXml(Fixture.Read(fixture)));

    [Fact]
    public void Reads_a_youtube_channel_feed()
    {
        var feed = Parse("youtube-channel.xml");

        Assert.Equal("Canal de Teste", feed.Title);
        var video = feed.Items[0];
        Assert.Equal("video000001", video.ExternalId);
        Assert.Equal("https://www.youtube.com/watch?v=video000001", video.Url);
        Assert.Equal("O que mudou no .NET 10", video.Title);
        Assert.Equal("Canal de Teste", video.Author);
        Assert.Equal(new DateTimeOffset(2026, 12, 19, 20, 0, 0, TimeSpan.Zero), video.PublishedAt);
        Assert.Equal("Neste vídeo eu mostro as novidades & o que quebra.", video.Excerpt);
        Assert.Equal("https://i1.ytimg.com/vi/video000001/hqdefault.jpg", video.ThumbnailUrl);
    }

    [Fact]
    public void Reads_medium_with_its_body_as_plain_text()
    {
        var post = Assert.Single(Parse("medium-tag.xml").Items);

        Assert.Equal("10 C# tricks you won’t believe", post.Title);
        Assert.Equal("Some One", post.Author);
        Assert.Equal("https://medium.com/p/abc123", post.ExternalId);
        Assert.Equal("Trick one: use var.\n\nTrick two is a secret.", post.Content);
        Assert.DoesNotContain("alert", post.Content);
        Assert.Equal("https://cdn-images-1.medium.com/max/1024/1*cover.png", post.ThumbnailUrl);
    }

    [Fact]
    public void Reads_github_releases_atom()
    {
        var feed = Parse("github-releases.atom");

        Assert.Equal("en-US", feed.Language);
        var release = Assert.Single(feed.Items);
        Assert.Equal(".NET 10.0.2", release.Title);
        Assert.Equal("https://github.com/dotnet/runtime/releases/tag/v10.0.2", release.Url);
        Assert.Equal("Fixes in the GC.", release.Content);
        Assert.Equal("en-US", release.Extra.Language);
    }

    [Fact]
    public void Reads_rss_dates_enclosures_and_named_zones()
    {
        var items = Parse("blog.rss").Items;

        Assert.Equal(new DateTimeOffset(2026, 12, 18, 13, 0, 0, TimeSpan.Zero), items[0].PublishedAt);
        Assert.Equal("Um texto curto.", items[0].Excerpt);
        Assert.Equal("https://blog.example.com/capa.jpg", items[0].ThumbnailUrl);
        Assert.Equal("pt-br", items[0].Extra.Language);
        // "EST" is not read by .NET: the zone is dropped and the time taken as UTC rather than losing the date.
        Assert.Equal(new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero), items[1].PublishedAt);
    }

    [Fact]
    public void Ignores_a_dtd_instead_of_expanding_it()
    {
        const string hostile = """<?xml version="1.0"?><!DOCTYPE r [<!ENTITY a "aaaa">]><rss version="2.0"><channel><title>t</title></channel></rss>""";
        Assert.Equal("t", FeedParser.Parse(FeedHttp.ParseXml(hostile)).Title);
    }
}
