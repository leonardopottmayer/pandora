using Xunit;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Domain.Cards;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

namespace Pottmayer.Pandora.Modules.Study.Tests;

public sealed class CardKindTests
{
    private static JsonObject Json(string json) => JsonNode.Parse(json)!.AsObject();

    public static TheoryData<ICardKind, string> Valid => new()
    {
        { new BasicCardKind(), """{"front":"What is CQRS?","back":"Separate reads from writes."}""" },
        { new MultipleChoiceCardKind(), """{"question":"Pick the primes","options":["2","4","5"],"correct":[0,2],"explanation":"4 = 2*2"}""" },
        { new ShortAnswerCardKind(), """{"question":"Capital of Brazil?","answer":"Brasília","accept":["Brasilia"]}""" },
        { new ExplainCardKind(), """{"prompt":"Explain the outbox pattern","keyPoints":["same transaction","relay publishes later"]}""" },
    };

    public static TheoryData<ICardKind, string> Invalid => new()
    {
        { new BasicCardKind(), """{"front":"x"}""" },
        { new BasicCardKind(), """{"front":"  ","back":"y"}""" },
        { new BasicCardKind(), """{"front":1,"back":"y"}""" },
        { new MultipleChoiceCardKind(), """{"question":"q","options":["only one"],"correct":[0]}""" },
        { new MultipleChoiceCardKind(), """{"question":"q","options":["a","b"],"correct":[]}""" },
        { new MultipleChoiceCardKind(), """{"question":"q","options":["a","b"],"correct":[2]}""" },
        { new MultipleChoiceCardKind(), """{"question":"q","options":["a","b"],"correct":[0,0]}""" },
        { new MultipleChoiceCardKind(), """{"question":"q","options":["a",""],"correct":[0]}""" },
        { new ShortAnswerCardKind(), """{"question":"q"}""" },
        { new ShortAnswerCardKind(), """{"question":"q","answer":"a","accept":"b"}""" },
        { new ExplainCardKind(), """{"prompt":"p","keyPoints":[]}""" },
    };

    [Theory, MemberData(nameof(Valid))]
    public void Valid_content_passes(ICardKind kind, string json) => Assert.True(kind.Validate(Json(json)).IsSuccess);

    [Theory, MemberData(nameof(Invalid))]
    public void Invalid_content_fails(ICardKind kind, string json) => Assert.False(kind.Validate(Json(json)).IsSuccess);

    [Theory, MemberData(nameof(Valid))]
    public void The_review_prompt_never_shows_the_answer(ICardKind kind, string json)
    {
        var prompt = kind.ForReview(Json(json)).ToJsonString();
        foreach (var secret in new[] { "Separate reads", "\"correct\"", "4 = 2*2", "Brasília", "Brasilia", "same transaction" })
            Assert.DoesNotContain(secret, prompt);
    }

    [Fact]
    public void A_multiple_choice_prompt_says_when_more_than_one_option_is_right()
    {
        var prompt = new MultipleChoiceCardKind().ForReview(Json("""{"question":"q","options":["a","b","c"],"correct":[0,2]}"""));
        Assert.True(prompt["multiple"]!.GetValue<bool>());
        Assert.Equal(3, prompt["options"]!.AsArray().Count);
    }

    [Theory]
    [InlineData("  brasilia ", Rating.Good)]
    [InlineData("BRASÍLIA", Rating.Good)]
    [InlineData("Rio de   Janeiro", Rating.Again)]
    [InlineData("", Rating.Again)]
    public async Task Exact_compares_short_answers_ignoring_case_accents_and_spaces(string answer, Rating expected)
    {
        var content = Json("""{"question":"Capital of Brazil?","answer":"Brasília","accept":["Rio de Janeiro (until 1960)"]}""");
        var graded = await new ExactGrader().GradeAsync(new GradeRequest(Guid.NewGuid(), "short-answer", content, answer));
        Assert.Equal(expected, graded.Value!.Rating);
    }

    [Theory]
    [InlineData("2, 0", Rating.Good)]
    [InlineData("0", Rating.Again)]
    [InlineData("0,1,2", Rating.Again)]
    [InlineData("x", Rating.Again)]
    public async Task Exact_compares_the_chosen_options_as_a_set(string answer, Rating expected)
    {
        var content = Json("""{"question":"q","options":["a","b","c"],"correct":[0,2]}""");
        var graded = await new ExactGrader().GradeAsync(new GradeRequest(Guid.NewGuid(), "multiple-choice", content, answer));
        Assert.Equal(expected, graded.Value!.Rating);
    }

    [Fact]
    public async Task Exact_has_no_opinion_on_a_kind_it_cannot_compare()
    {
        var graded = await new ExactGrader().GradeAsync(new GradeRequest(Guid.NewGuid(), "basic", Json("""{"front":"f","back":"b"}"""), null));
        Assert.Null(graded.Value!.Rating);
    }
}
