using Pottmayer.Pandora.Modules.Career.Application.Achievements;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Xunit;

namespace Pottmayer.Pandora.Modules.Career.Tests;

/// <summary>Achievement rules and "Write with AI" (spec §8).</summary>
public sealed class AchievementTests
{
    private static readonly TimeProvider Time = TimeProvider.System;

    private static AchievementFields Fields(string format = "star", string language = "en", string title = "Faster billing", string text = "Cut billing time by 40%.") =>
        new(null, null, title, format, " Slow  ", null, "Moved to a queue", "40% faster", "40%", text, language);

    [Fact]
    public void An_achievement_needs_a_title_a_text_a_known_format_and_language()
    {
        Assert.True(Achievement.Create(Guid.NewGuid(), Fields(), Time).IsSuccess);
        Assert.False(Achievement.Create(Guid.NewGuid(), Fields(title: " "), Time).IsSuccess);
        Assert.False(Achievement.Create(Guid.NewGuid(), Fields(text: ""), Time).IsSuccess);
        Assert.False(Achievement.Create(Guid.NewGuid(), Fields(format: "car"), Time).IsSuccess);
        Assert.False(Achievement.Create(Guid.NewGuid(), Fields(language: "es"), Time).IsSuccess);
        Assert.Equal("Slow", Achievement.Create(Guid.NewGuid(), Fields(), Time).Value!.Situation);
    }

    [Fact]
    public void The_answer_keeps_only_the_fields_of_the_format_and_the_questions()
    {
        const string answer = """
            ```json
            { "title": "Faster billing", "situation": "Slow", "task": "Speed up", "action": "Queue", "result": "Faster",
              "metric": null, "text": "Cut billing time.", "missing": ["Which number shows the result?", " "] }
            ```
            """;
        var xyz = AchievementWriting.Parse(answer, "xyz")!;
        Assert.Null(xyz.Situation);
        Assert.Null(xyz.Task);
        Assert.Equal("Queue", xyz.Action);
        Assert.Equal(["Which number shows the result?"], xyz.Missing);

        var free = AchievementWriting.Parse(answer, "free")!;
        Assert.Null(free.Action);
        Assert.Equal("Cut billing time.", free.Text);

        Assert.Equal("Slow", AchievementWriting.Parse(answer, "star")!.Situation);
    }

    [Theory]
    [InlineData("I cannot do that.")]
    [InlineData("""{ "title": "Only a title" }""")]
    public void An_answer_without_title_and_text_is_refused(string answer) =>
        Assert.Null(AchievementWriting.Parse(answer, "star"));

    [Fact]
    public void The_context_has_the_work_and_the_notes()
    {
        var entry = LogEntry.Create(Guid.NewGuid(), new LogEntryFields(new DateOnly(2026, 3, 2), "delivery", "Shipped the queue", null, null), Time).Value!;
        var text = AchievementWriting.Context(new AchievementContext("Acme", "Developer", null, [entry], "It halved the support tickets"));
        Assert.Contains("Developer at Acme", text);
        Assert.Contains("2026-03-02 (delivery): Shipped the queue", text);
        Assert.Contains("halved the support tickets", text);
    }
}
