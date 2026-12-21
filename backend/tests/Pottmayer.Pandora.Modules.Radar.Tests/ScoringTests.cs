using Pottmayer.Pandora.Modules.Radar.Application.Scoring;
using Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;
using Xunit;

namespace Pottmayer.Pandora.Modules.Radar.Tests;

public sealed class ScoringTests
{
    [Fact]
    public void Reads_relevance_answers_checking_numbers_and_ranges()
    {
        const string answer = """
            ```json
            [
              {"n": 1, "relevance": 87, "summary": "Releases .NET 11.", "reason": "Core topic.", "tags": ["dotnet", "release", "dotnet", "", "a", "b", "c", "d"]},
              {"n": 2, "relevance": 140, "summary": null},
              {"n": 9, "relevance": 50},
              {"n": 3, "relevance": "12"}
            ]
            ```
            """;

        var scores = ScoringPrompts.ParseRelevance(answer, count: 3)!;

        Assert.Equal([1, 2, 3], scores.Select(s => s.N).Order());
        var first = scores.Single(s => s.N == 1);
        Assert.Equal((87, "Releases .NET 11.", "Core topic."), (first.Relevance, first.Summary, first.Reason));
        Assert.Equal(["dotnet", "release", "a", "b", "c"], first.Tags);
        Assert.Equal(100, scores.Single(s => s.N == 2).Relevance);
        Assert.Equal(12, scores.Single(s => s.N == 3).Relevance);
    }

    [Fact]
    public void An_unreadable_answer_is_null()
    {
        Assert.Null(ScoringPrompts.ParseRelevance("I cannot help with that.", 2));
        Assert.Null(ScoringPrompts.ParseRelevance("""{"n": {"x": 1}}""", 2));
        Assert.Null(ScoringPrompts.ParseQuality("""{"score": 3}"""));
    }

    [Fact]
    public void Reads_a_quality_answer()
    {
        var q = ScoringPrompts.ParseQuality("""{"quality": 22.6, "reason": "Clickbait: the title promises 7 habits, the post lists 2."}""")!;
        Assert.Equal(23, q.Quality);
        Assert.StartsWith("Clickbait", q.Reason);
    }

    [Fact]
    public void The_reader_takes_the_article_and_leaves_short_pages()
    {
        var body = string.Join(" ", Enumerable.Repeat("Real words about the garbage collector.", 20));
        var html = $"<html><body><nav>Home Blog About</nav><article><h1>GC</h1><p>{body}</p></article><footer>©</footer></body></html>";

        var text = ContentReader.Extract(html)!;

        Assert.StartsWith("GC", text);
        Assert.DoesNotContain("Home Blog", text);
        Assert.Null(ContentReader.Extract("<html><body><main>Subscribe to read.</main></body></html>"));
    }

    [Fact]
    public void Quality_answers_place_the_item_in_a_story()
    {
        Assert.Equal(2, ScoringPrompts.ParseQuality("""{"quality": 80, "reason": "News", "story": 2}""")!.Story);
        var started = ScoringPrompts.ParseQuality("""{"quality": 80, "story": " .NET 11 released "}""")!;
        Assert.Equal((null, ".NET 11 released"), (started.Story, started.NewStory));
        var none = ScoringPrompts.ParseQuality("""{"quality": 80}""")!;
        Assert.Equal((null, null), (none.Story, none.NewStory));
    }
}
