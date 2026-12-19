using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Xunit;

namespace Pottmayer.Pandora.Modules.Career.Tests;

/// <summary>Rule profiles, document content and the rule checks (spec §9.1, §9.2).</summary>
public sealed class DocumentTests
{
    private static readonly TimeProvider Time = TimeProvider.System;

    private static RuleProfileFields Profile(int? min = 2, int? max = 4, int? pages = 1, string format = "any") =>
        new("Backend EN", "en", pages, min, max, format, true, [], null);

    private static RuleSet Rules(int? min = null, int? max = null, string format = "any", bool metric = false, params Guid[] highlight) =>
        new("r", "en", null, min, max, format, metric, highlight, null);

    private static DocumentContent Content(params DocumentBullet[] bullets) => new(null, null,
    [
        new("experience", null, null, [new(null, null, "Engineer", "Acme", null, "2022 – now", bullets)], null),
        new("skills", null, null, null, [new("Backend", ["C#", "PostgreSQL"])]),
    ]);

    [Fact]
    public void A_rule_profile_needs_a_name_known_values_and_a_minimum_not_above_the_maximum()
    {
        Assert.True(RuleProfile.Create(Guid.NewGuid(), Profile(), Time).IsSuccess);
        Assert.False(RuleProfile.Create(Guid.NewGuid(), Profile() with { Name = " " }, Time).IsSuccess);
        Assert.False(RuleProfile.Create(Guid.NewGuid(), Profile(min: 5, max: 3), Time).IsSuccess);
        Assert.False(RuleProfile.Create(Guid.NewGuid(), Profile(pages: 0), Time).IsSuccess);
        Assert.False(RuleProfile.Create(Guid.NewGuid(), Profile(format: "free"), Time).IsSuccess);
        Assert.False(RuleProfile.Create(Guid.NewGuid(), Profile() with { Language = "es" }, Time).IsSuccess);
    }

    [Fact]
    public void Content_parses_the_document_json_and_refuses_anything_else()
    {
        var parsed = DocumentContent.Parse("""{"summary":"Hi","sections":[{"kind":"text","title":"About","body":"x"}],"extra":1}""");
        Assert.Equal("Hi", parsed!.Summary);
        Assert.Equal("text", Assert.Single(parsed.Sections).Kind);
        Assert.Null(DocumentContent.Parse("""{"summary":"no sections"}"""));
        Assert.Null(DocumentContent.Parse("""{"sections":[{"title":"no kind"}]}"""));
        Assert.Null(DocumentContent.Parse("[1,2]"));
        Assert.Null(DocumentContent.Parse("not json"));
    }

    [Fact]
    public void A_resume_needs_a_known_template()
    {
        var json = Content().ToJson();
        DocumentFields Fields(string? template) => new("resume", "Acme 2026", null, null, template, "en", null, null, json);
        Assert.True(Document.Create(Guid.NewGuid(), Fields("classic"), "manual", null, Time).IsSuccess);
        Assert.False(Document.Create(Guid.NewGuid(), Fields(null), "manual", null, Time).IsSuccess);
        Assert.False(Document.Create(Guid.NewGuid(), Fields("fancy"), "manual", null, Time).IsSuccess);
    }

    [Fact]
    public void Bullets_per_position_outside_the_range_warn()
    {
        var one = Content(new DocumentBullet(null, "Built the billing"));
        var warning = Assert.Single(DocumentChecks.Check(one, Rules(min: 2, max: 4), new Dictionary<Guid, string>(), new Dictionary<Guid, string>()));
        Assert.Equal((DocumentChecks.AchievementsPerPosition, "Engineer", 1), (warning.Rule, warning.Subject, warning.Count));
        Assert.Empty(DocumentChecks.Check(one, Rules(min: 1, max: 1), new Dictionary<Guid, string>(), new Dictionary<Guid, string>()));
    }

    [Theory]
    [InlineData("Cut costs by 30%", true)]
    [InlineData("Saved R$ 1 mi", true)]
    [InlineData("Saved €10k", true)]
    [InlineData("Led the team of three", false)]
    public void A_number_is_a_digit_a_percent_or_a_currency(string text, bool expected) =>
        Assert.Equal(expected, DocumentChecks.HasNumber(text));

    [Fact]
    public void Metric_format_and_highlighted_technology_rules_warn_per_bullet_and_technology()
    {
        var star = Guid.NewGuid();
        var xyz = Guid.NewGuid();
        var kafka = Guid.NewGuid();
        var csharp = Guid.NewGuid();
        var content = Content(new(star, "Led the migration"), new(xyz, "Cut 40% of the latency"), new(null, "Typed by hand"));
        var formats = new Dictionary<Guid, string> { [star] = "star", [xyz] = "xyz" };
        var technologies = new Dictionary<Guid, string> { [kafka] = "Kafka", [csharp] = "c#" };

        var warnings = DocumentChecks.Check(content, Rules(format: "xyz", metric: true, highlight: [kafka, csharp]), formats, technologies);

        Assert.Equal(
            [(DocumentChecks.RequireMetric, "Led the migration"), (DocumentChecks.RequireMetric, "Typed by hand"),
             (DocumentChecks.AchievementFormat, "Led the migration"), (DocumentChecks.HighlightTechnology, "Kafka")],
            warnings.Select(w => (w.Rule, w.Subject)));
    }

    [Fact]
    public void A_highlighted_technology_counts_in_a_readme_or_a_repository_description()
    {
        var kafka = Guid.NewGuid();
        var dotnet = Guid.NewGuid();
        var github = DocumentContent.Parse("""
            {"sections":[{"kind":"readme","body":"I build event-driven systems with **Kafka**."},
             {"kind":"repositories","items":[{"title":"pandora","description":"A modular monolith in .NET"}]}]}
            """)!;

        var warnings = DocumentChecks.Check(github, Rules(highlight: [kafka, dotnet]), new Dictionary<Guid, string>(),
            new Dictionary<Guid, string> { [kafka] = "Kafka", [dotnet] = ".NET" });

        Assert.Empty(warnings);
        Assert.Equal("A modular monolith in .NET", Assert.Single(github.Sections[1].Items!).Description);
    }
}
