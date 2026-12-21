using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;
using Pottmayer.Pandora.Modules.Radar.Tests.Fakes;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Xunit;

namespace Pottmayer.Pandora.Modules.Radar.Tests;

/// <summary>R4: the search plugins against recorded answers.</summary>
public sealed class SearchPluginTests
{
    [Fact]
    public void YouTube_search_keeps_videos_decodes_titles_and_marks_lives()
    {
        var items = YouTubePlugin.ParseSearch(Fixture.Read("youtube-search.json"));

        Assert.Equal(2, items.Count);
        var first = items[0];
        Assert.Equal(("vid0000001a", "https://www.youtube.com/watch?v=vid0000001a", "Lançamento do .NET 11 & C# 15", "Canal Dev"),
            (first.ExternalId, first.Url, first.Title, first.Author));
        Assert.Equal("https://i.ytimg.com/vi/vid0000001a/mqdefault.jpg", first.ThumbnailUrl);
        Assert.False(first.Extra.IsLive);
        Assert.True(items[1].Extra.IsLive);
        Assert.Null(items[1].Excerpt);
    }

    [Fact]
    public async Task YouTube_search_needs_the_api_key()
    {
        // Through the interface, as the fetch job sees it: its defaults (false, NotSupported) must not win.
        IRadarPlugin plugin = new YouTubePlugin(new HttpClient(new FakeHttpHandler([])), Options.Create(new RadarOptions()));
        Assert.False(plugin.CanSearch);
        await Assert.ThrowsAsync<InvalidOperationException>(() => plugin.SearchAsync(".NET", null, null));
    }

    [Fact]
    public void YouTube_can_search_with_the_api_key()
    {
        var options = new RadarOptions();
        options.YouTube.ApiKey = "key";
        IRadarPlugin plugin = new YouTubePlugin(new HttpClient(new FakeHttpHandler([])), Options.Create(options));
        Assert.True(plugin.CanSearch);
    }

    [Fact]
    public async Task Hacker_news_keeps_stories_over_the_minimum_and_links_the_discussion_when_there_is_no_url()
    {
        var plugin = new HackerNewsPlugin(new HttpClient(new FakeHttpHandler(new()
        {
            ["https://hn.algolia.com/api/v1/search_by_date?tags=front_page&hitsPerPage=50"] = "hacker-news.json",
            [new Uri("https://hn.algolia.com/api/v1/search_by_date?tags=story&hitsPerPage=50&query=%22.NET%22").ToString()] = "hacker-news.json",
        })));

        var front = await plugin.FetchAsync(new Dictionary<string, string> { [HackerNewsPlugin.MinPointsKey] = "100" }, null);
        var only = Assert.Single(front.Items);
        Assert.Equal(("https://example.org/pg-queue", 312, 88), (only.Url, only.Extra.Points, only.Extra.Comments));

        var search = await plugin.SearchAsync(".NET", null, null);
        Assert.Equal(2, search.Items.Count); // the untitled hit is a comment, not a story
        var ask = search.Items[1];
        Assert.Equal("https://news.ycombinator.com/item?id=41000002", ask.Url);
        Assert.StartsWith("I follow a few blogs.", ask.Excerpt);
    }

    [Theory]
    [InlineData("pt-BR", "hl=pt-BR&gl=BR&ceid=BR:pt-419")]
    [InlineData(null, "hl=en-US&gl=US&ceid=US:en")]
    public void Google_news_reads_the_edition_of_the_language(string? language, string edition) =>
        Assert.EndsWith(edition, GoogleNewsPlugin.SearchUrl(".NET", language));

    [Theory]
    [InlineData(".NET 10", "\".NET 10\"")]
    [InlineData(" rust ", "\"rust\"")]
    [InlineData("\"rust\" async", "\"rust\" async")]
    public void Hacker_news_searches_the_topic_as_a_phrase(string query, string expected) =>
        Assert.Equal(expected, HackerNewsPlugin.Phrase(query));

    [Fact]
    public async Task Google_news_search_reads_its_rss()
    {
        var plugin = new GoogleNewsPlugin(new HttpClient(new FakeHttpHandler(new()
        {
            [new Uri(GoogleNewsPlugin.SearchUrl(".NET", "pt")).ToString()] = "google-news.rss",
        })));

        var result = await plugin.SearchAsync(".NET", "pt", null);

        Assert.Equal(["Microsoft lança o .NET 11 - Tecnoblog", ".NET 11 chega com novidades em IA - G1"], result.Items.Select(i => i.Title));
        Assert.All(result.Items, i => Assert.StartsWith("https://news.google.com/rss/articles/", i.Url));
    }

    [Fact]
    public void YouTube_subscriptions_become_channel_sources_and_give_the_next_page()
    {
        var (channels, next) = YouTubeSubscriptions.Parse(Fixture.Read("youtube-subscriptions.json"));

        Assert.Equal("CDIQAA", next);
        Assert.Equal(["Mano Deyvin", "Lucas Montano"], channels.Select(c => c.Name));
        Assert.Equal(YouTubePlugin.FeedUrl("UCabcdefghijklmnopqrstuv"), channels[0].Config[FeedPlugin.FeedUrlKey]);
        Assert.Equal("UCzyxwvutsrqponmlkjihgfe", channels[1].Config[YouTubePlugin.ChannelIdKey]);
        Assert.Null(channels[1].IconUrl);
    }
}
