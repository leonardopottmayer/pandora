using Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;
using Pottmayer.Pandora.Modules.Radar.Tests.Fakes;
using Xunit;

namespace Pottmayer.Pandora.Modules.Radar.Tests;

public sealed class PluginTests
{
    [Theory]
    [InlineData("@manodeyvin", "https://www.youtube.com/@manodeyvin")]
    [InlineData("https://www.youtube.com/@LucasMontano/videos", "https://www.youtube.com/@LucasMontano")]
    [InlineData("youtube.com/channel/UCabcdefghijklmnopqrstuv/featured", "https://www.youtube.com/channel/UCabcdefghijklmnopqrstuv")]
    [InlineData("https://youtube.com/c/Old", "https://www.youtube.com/c/Old")]
    [InlineData("https://www.youtube.com/watch?v=abc", null)]
    public void YouTube_finds_the_channel_page(string input, string? expected) =>
        Assert.Equal(expected, YouTubePlugin.ChannelUrl(input));

    [Fact]
    public async Task YouTube_marks_the_videos_in_the_shorts_playlist()
    {
        const string channelId = "UCabcdefghijklmnopqrstuv";
        var handler = new FakeHttpHandler(new()
        {
            [YouTubePlugin.FeedUrl(channelId)] = "youtube-channel.xml",
            ["https://www.youtube.com/feeds/videos.xml?playlist_id=UUSHabcdefghijklmnopqrstuv"] = "youtube-shorts.xml",
        });
        var plugin = new YouTubePlugin(new HttpClient(handler));

        var result = await plugin.FetchAsync(new Dictionary<string, string>
        {
            [FeedPlugin.FeedUrlKey] = YouTubePlugin.FeedUrl(channelId), [YouTubePlugin.ChannelIdKey] = channelId,
        }, null);

        Assert.False(result.Items.Single(i => i.ExternalId == "video000001").Extra.IsShort);
        Assert.True(result.Items.Single(i => i.ExternalId == "short000002").Extra.IsShort);
        // The lives playlist does not exist for this channel (404): nothing is a live.
        Assert.All(result.Items, i => Assert.False(i.Extra.IsLive));
    }

    [Theory]
    [InlineData("https://medium.com/@someone", "@someone")]
    [InlineData("@someone/posts", "@someone")]
    [InlineData("https://medium.com/tag/dotnet/latest", "tag/dotnet")]
    [InlineData("https://medium.com/feed/tag/ai", "tag/ai")]
    [InlineData("https://someone.medium.com/", "@someone")]
    [InlineData("https://medium.com/better-programming", "better-programming")]
    [InlineData("https://example.com/blog", null)]
    public void Medium_turns_an_address_into_its_feed_path(string input, string? expected) =>
        Assert.Equal(expected, MediumPlugin.FeedPath(input));

    [Theory]
    [InlineData("dotnet/runtime", "dotnet/runtime")]
    [InlineData("https://github.com/nodejs/node/releases", "nodejs/node")]
    [InlineData("r/dotnet", null)]
    [InlineData("https://gitlab.com/a/b", null)]
    [InlineData("just-text", null)]
    public void GitHub_reads_owner_and_repo(string input, string? expected) =>
        Assert.Equal(expected, GitHubReleasesPlugin.Repo(input));

    [Theory]
    [InlineData("r/dotnet", "dotnet")]
    [InlineData("https://www.reddit.com/r/csharp/top/", "csharp")]
    [InlineData("dotnet", "dotnet")]
    public void Reddit_reads_the_subreddit(string input, string expected) =>
        Assert.Equal(expected, RedditPlugin.Subreddit(input));

    [Fact]
    public void Reddit_skips_pinned_and_low_score_posts_and_keeps_the_score()
    {
        var items = RedditPlugin.Parse(Fixture.Read("reddit-hot.json"), minScore: 50);

        Assert.Equal(["t3_link", "t3_self"], items.Select(i => i.ExternalId));
        var link = items[0];
        Assert.Equal("https://devblogs.microsoft.com/dotnet/announcing-dotnet-10/", link.Url);
        Assert.Equal(420, link.Extra.Points);
        Assert.Equal(88, link.Extra.Comments);
        Assert.Equal("https://www.reddit.com/r/dotnet/comments/self/how_do_you/", items[1].Url);
        Assert.Equal("I keep going back and forth.", items[1].Content);
    }

    [Fact]
    public async Task A_page_without_a_feed_link_is_tried_at_the_usual_feed_paths()
    {
        var handler = new FakeHttpHandler(new()
        {
            ["https://blog.example.com/dotnet/"] = "blog-page.html",
            ["https://blog.example.com/dotnet/feed/"] = "blog.rss",
        });
        var plugin = new RssPlugin(new HttpClient(handler));

        var result = await plugin.ResolveAsync(new Dictionary<string, string> { ["url"] = "https://blog.example.com/dotnet/" });

        Assert.True(result.IsSuccess);
        Assert.Equal("https://blog.example.com/dotnet/feed/", result.Value.Config[FeedPlugin.FeedUrlKey]);
    }

    [Fact]
    public async Task A_not_modified_answer_brings_no_items_and_keeps_the_state()
    {
        var handler = new NotModifiedHandler();
        var plugin = new RssPlugin(new HttpClient(handler));
        const string state = """{"ETag":"\"v1\"","LastModified":null}""";

        var result = await plugin.FetchAsync(new Dictionary<string, string> { [FeedPlugin.FeedUrlKey] = "https://blog.example.com/feed" }, state);

        Assert.Empty(result.Items);
        Assert.Equal(state, result.State);
        Assert.Equal("\"v1\"", handler.IfNoneMatch);
    }

    private sealed class NotModifiedHandler : HttpMessageHandler
    {
        public string? IfNoneMatch { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            IfNoneMatch = request.Headers.IfNoneMatch.FirstOrDefault()?.ToString();
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.NotModified));
        }
    }
}
