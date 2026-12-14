using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Cards;
using Xunit;

namespace Pottmayer.Pandora.Modules.Study.Tests;

public sealed class CardGenerationTests
{
    private static NoteStudyBlock Block(string id, int length, bool heading = false) =>
        new(id, (heading ? "# " : string.Empty) + new string('x', length - (heading ? 2 : 0)));

    [Fact]
    public void A_page_that_fits_is_one_part()
    {
        var parts = CardGeneration.Split([Block("a", 100, heading: true), Block("b", 200)]);
        Assert.Equal(["a", "b"], Assert.Single(parts).Select(b => b.Id));
    }

    [Fact]
    public void A_long_page_is_cut_at_headings_and_a_long_section_between_blocks()
    {
        var blocks = new[]
        {
            Block("h1", 10, heading: true), Block("p1", 20_000),
            Block("h2", 10, heading: true), Block("p2", 20_000),
            Block("h3", 10, heading: true), Block("p3", 30_000), Block("p4", 30_000),
        };

        var parts = CardGeneration.Split(blocks);

        Assert.Equal([["h1", "p1"], ["h2", "p2"], ["h3", "p3"], ["p4"]], parts.Select(p => p.Select(b => b.Id).ToArray()));
        Assert.All(parts, p => Assert.True(p.Sum(b => b.Text.Length) <= CardGeneration.MaxPartLength));
    }

    [Fact]
    public void The_count_is_shared_by_length_with_at_least_one_per_part()
    {
        Assert.Equal(5, CardGeneration.CountFor([Block("a", 1000)], 1000, 5));
        Assert.Equal(4, CardGeneration.CountFor([Block("a", 750)], 1000, 5));
        Assert.Equal(1, CardGeneration.CountFor([Block("a", 10)], 1000, 5));
    }

    [Theory]
    [InlineData("""{"cards": [{"kind": "basic", "content": {"front": "f", "back": "b"}, "blocks": ["p1", 3]}]}""")]
    [InlineData("""[{"kind": "basic", "content": {"front": "f", "back": "b"}, "blocks": ["p1"]}]""")]
    [InlineData("```json\n{\"cards\": [{\"kind\": \"basic\", \"content\": {\"front\": \"f\", \"back\": \"b\"}, \"blocks\": [\"p1\"]}]}\n```")]
    public void The_reply_is_read_as_json_with_or_without_a_fence(string reply)
    {
        var card = Assert.Single(CardGeneration.Parse(reply)!);
        Assert.Equal("basic", card.Kind);
        Assert.Equal("f", card.Content["front"]!.GetValue<string>());
        Assert.Equal(["p1"], card.Blocks);
    }

    [Theory]
    [InlineData("Here are your cards!")]
    [InlineData("""{"items": []}""")]
    [InlineData("42")]
    public void A_reply_that_is_not_the_json_asked_for_is_null(string reply) => Assert.Null(CardGeneration.Parse(reply));

    [Fact]
    public void Entries_without_a_kind_or_content_are_skipped() =>
        Assert.Empty(CardGeneration.Parse("""[{"kind": "basic"}, {"content": {}}, "text"]""")!);

    [Fact]
    public void Null_fields_are_dropped_so_optional_ones_validate()
    {
        var card = Assert.Single(CardGeneration.Parse(
            """[{"kind": "multiple-choice", "content": {"question": "q", "options": ["a", "b"], "correct": [1], "explanation": null}}]""")!);
        Assert.False(card.Content.ContainsKey("explanation"));
        Assert.True(new MultipleChoiceCardKind().Validate(card.Content).IsSuccess);
    }

    [Fact]
    public void Questions_compare_without_case_spacing_or_punctuation()
    {
        var kind = new BasicCardKind();
        Assert.Equal(
            CardGeneration.QuestionKey(kind, new JsonObject { ["front"] = "What is a topic?", ["back"] = "x" }),
            CardGeneration.QuestionKey(kind, new JsonObject { ["front"] = "  what IS a   topic?! ", ["back"] = "y" }));
        Assert.Equal("explain sagas", CardGeneration.QuestionKey(new ExplainCardKind(), new JsonObject { ["prompt"] = "Explain: sagas.", ["keyPoints"] = new JsonArray("a") }));
    }
}
