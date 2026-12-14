using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Cards;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Xunit;

namespace Pottmayer.Pandora.Modules.Study.Tests;

public sealed class AiGraderTests
{
    private static readonly JsonObject Explain = new() { ["prompt"] = "Explain sagas.", ["keyPoints"] = new JsonArray("local transactions", "compensation") };

    [Theory]
    [InlineData("{\"rating\": \"good\", \"feedback\": \"Right.\"}", Rating.Good, "Right.")]
    [InlineData("```json\n{\"rating\": \" EASY \"}\n```", Rating.Easy, null)]
    [InlineData("{\"rating\": \"again\", \"feedback\": \"  \"}", Rating.Again, null)]
    public void Replies_are_parsed(string reply, Rating rating, string? feedback) =>
        Assert.Equal(new GradeSuggestion(rating, feedback), AiGrader.Parse(reply));

    [Theory]
    [InlineData("good")]
    [InlineData("{\"rating\": \"perfect\"}")]
    [InlineData("{\"rating\": 3}")]
    [InlineData("[]")]
    public void Anything_else_is_not_a_grade(string reply) => Assert.Null(AiGrader.Parse(reply));

    [Fact]
    public async Task The_assistant_reads_the_key_points_and_the_answer()
    {
        var fake = new Fake("{\"rating\": \"hard\", \"feedback\": \"Missing compensation.\"}");
        var graded = await new AiGrader(fake).GradeAsync(new GradeRequest(Guid.NewGuid(), "explain", Explain, "Each step commits locally."));
        Assert.Equal(new GradeSuggestion(Rating.Hard, "Missing compensation."), graded.Value);
        Assert.Contains("compensation", fake.Text);
        Assert.Contains("Each step commits locally.", fake.Text);
    }

    [Fact]
    public async Task No_call_for_an_empty_answer_an_exact_match_or_an_untyped_kind()
    {
        var fake = new Fake("{\"rating\": \"easy\"}");
        var grader = new AiGrader(fake);
        var shortAnswer = new JsonObject { ["question"] = "Port?", ["answer"] = "9092" };

        Assert.Equal(Rating.Again, (await grader.GradeAsync(new GradeRequest(Guid.Empty, "explain", Explain, " "))).Value!.Rating);
        Assert.Equal(Rating.Good, (await grader.GradeAsync(new GradeRequest(Guid.Empty, "short-answer", shortAnswer, "9092"))).Value!.Rating);
        Assert.Null((await grader.GradeAsync(new GradeRequest(Guid.Empty, "basic", new JsonObject { ["front"] = "f", ["back"] = "b" }, null))).Value!.Rating);
        Assert.Equal(0, fake.Calls);
    }

    [Fact]
    public async Task A_provider_failure_or_a_bad_reply_fails()
    {
        var failing = new Fake(Result<string>.Failure([Error.Validation("Assistant.NotEnabled", "No assistant.")]));
        Assert.True((await new AiGrader(failing).GradeAsync(new GradeRequest(Guid.Empty, "explain", Explain, "x"))).IsFailure);
        Assert.True((await new AiGrader(new Fake("fine")).GradeAsync(new GradeRequest(Guid.Empty, "explain", Explain, "x"))).IsFailure);
    }

    private sealed class Fake(Result<string> reply) : ITextCompletion
    {
        public Fake(string reply) : this(Result<string>.Success(reply)) { }
        public string Text { get; private set; } = "";
        public int Calls { get; private set; }

        public Task<Result<string>> CompleteAsync(Guid userId, string instruction, string text, CancellationToken ct = default)
        {
            Calls++;
            Text = text;
            return Task.FromResult(reply);
        }
    }
}
