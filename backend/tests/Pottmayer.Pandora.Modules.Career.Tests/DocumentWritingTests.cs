using Pottmayer.Pandora.Modules.Career.Application.Documents;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Xunit;

namespace Pottmayer.Pandora.Modules.Career.Tests;

/// <summary>"Generate with AI" and "Refine" (spec §9.3): the prompt and reading the answer.</summary>
public sealed class DocumentWritingTests
{
    [Fact]
    public void The_answer_keeps_only_ids_the_user_owns()
    {
        var mine = Guid.NewGuid();
        var foreign = Guid.NewGuid();
        var answer = $$"""
            ```json
            {"summary":"Backend engineer","sections":[{"kind":"experience","items":[{"positionId":"{{foreign}}","title":"Engineer",
              "bullets":[{"achievementId":"{{mine}}","text":"Cut 40%"},{"achievementId":"{{foreign}}","text":"Made up"}]}]}]}
            ```
            """;

        var content = DocumentWriting.Parse(answer, new HashSet<Guid> { mine })!;

        var item = Assert.Single(Assert.Single(content.Sections).Items!);
        Assert.Null(item.PositionId);
        Assert.Equal([mine, null], item.Bullets!.Select(b => b.AchievementId));
        Assert.Null(DocumentWriting.Parse("Sorry, I cannot help.", new HashSet<Guid>()));
        Assert.Null(DocumentWriting.Parse("""{"summary":"no sections"}""", new HashSet<Guid>()));
    }

    [Fact]
    public void The_instruction_carries_the_rules_the_target_and_the_technologies_to_show()
    {
        var rules = new RuleSet("Backend EN", "en", 1, 2, 4, "xyz", true, [], "No buzzwords.");

        var instruction = DocumentWriting.GenerateInstruction("resume", "en", rules, ["Kafka"], "Senior backend at Acme", "Keep it short");

        Assert.Contains("At most 1 printed A4 page", instruction);
        Assert.Contains("2 to 4 bullets", instruction);
        Assert.Contains("XYZ", instruction);
        Assert.Contains("never invent one", instruction);
        Assert.Contains("No buzzwords.", instruction);
        Assert.Contains("Kafka", instruction);
        Assert.Contains("Senior backend at Acme", instruction);
        Assert.Contains("Keep it short", instruction);
        Assert.DoesNotContain("Target", DocumentWriting.GenerateInstruction("resume", "pt-BR", null, [], null, null));
    }

    [Fact]
    public void LinkedIn_and_GitHub_ask_for_their_own_sections_and_limits()
    {
        var linkedin = DocumentWriting.GenerateInstruction("linkedin", "en", null, [], null, null);
        var github = DocumentWriting.GenerateInstruction("github", "en", null, [], null, null);

        Assert.Contains("\"kind\": \"headline\"", linkedin);
        Assert.Contains("220 characters", linkedin);
        Assert.Contains("2,600 characters", linkedin);
        Assert.DoesNotContain("\"kind\": \"skills\"", linkedin);
        Assert.Contains("\"kind\": \"readme\"", github);
        Assert.Contains("\"kind\": \"repositories\"", github);
        Assert.Contains("No invented badges", github);
    }
}
