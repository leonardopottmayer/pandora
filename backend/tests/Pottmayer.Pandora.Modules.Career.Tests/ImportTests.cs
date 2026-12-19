using System.Text.Json;
using Pottmayer.Pandora.Modules.Career.Application.Drafts;
using Pottmayer.Pandora.Modules.Career.Application.Imports;
using Xunit;

namespace Pottmayer.Pandora.Modules.Career.Tests;

/// <summary>Reading the AI answer of an import and the matching suggestions (spec §7).</summary>
public sealed class ImportTests
{
    [Theory]
    [InlineData("Acme Ltda.", "ACME")]
    [InlineData("Acme S.A.", "acme")]
    [InlineData("Ação Tecnologia Inc", "acao tecnologia")]
    public void Company_names_match_ignoring_case_accents_and_suffixes(string a, string b) =>
        Assert.Equal(DraftMatching.CompanyKey(a), DraftMatching.CompanyKey(b));

    [Fact]
    public void A_company_called_only_by_a_suffix_keeps_its_name() =>
        Assert.Equal("sa", DraftMatching.CompanyKey("SA"));

    [Theory]
    [InlineData(".NET", "dotnet")]
    [InlineData("Postgres", "PostgreSQL")]
    [InlineData("nodejs", "Node.js")]
    public void Technologies_match_by_alias(string a, string b) =>
        Assert.Equal(DraftMatching.TechnologyKey(a), DraftMatching.TechnologyKey(b));

    [Fact]
    public void Periods_overlap_when_they_share_a_day_and_an_open_end_runs_on()
    {
        var start = new DateOnly(2020, 1, 1);
        Assert.True(DraftMatching.Overlaps(start, new DateOnly(2020, 12, 31), new DateOnly(2020, 12, 31), null));
        Assert.False(DraftMatching.Overlaps(start, new DateOnly(2020, 12, 31), new DateOnly(2021, 1, 1), null));
        Assert.True(DraftMatching.Overlaps(start, null, new DateOnly(2030, 1, 1), new DateOnly(2030, 2, 1)));
    }

    [Fact]
    public void An_answer_becomes_items_with_refs_partial_dates_and_known_values_only()
    {
        var items = ImportReading.Parse("""
            ```json
            {
              "companies": [{ "ref": "c1", "name": "Acme" }, { "ref": "c2", "name": "  " }],
              "positions": [{ "ref": "p1", "companyRef": "c1", "title": "Developer", "employmentType": "contractor",
                              "workMode": "remote", "startDate": "2021-03", "endDate": null, "technologies": ["C#", "", "C#"] }],
              "projects": [{ "ref": "j1", "positionRef": "p1", "name": "Billing", "startDate": "2022" }],
              "credentials": [{ "kind": "degree", "title": "BSc Computer Science", "institution": "UFSC" }]
            }
            ```
            """);

        Assert.NotNull(items);
        Assert.Equal(["company", "position", "project", "credential"], items!.Select(i => i.Kind));
        var position = JsonDocument.Parse(items[1].Payload).RootElement;
        Assert.Equal("c1", position.GetProperty("companyRef").GetString());
        Assert.Equal("other", position.GetProperty("employmentType").GetString());
        Assert.Equal("2021-03-01", position.GetProperty("startDate").GetString());
        Assert.Equal(["C#"], position.GetProperty("technologies").EnumerateArray().Select(t => t.GetString()));
        Assert.Equal("2022-01-01", JsonDocument.Parse(items[2].Payload).RootElement.GetProperty("startDate").GetString());
        Assert.Equal("course", JsonDocument.Parse(items[3].Payload).RootElement.GetProperty("kind").GetString());
    }

    [Theory]
    [InlineData("I could not read the resume.")]
    [InlineData("[1, 2]")]
    public void An_answer_that_is_not_the_json_asked_for_is_refused(string answer) =>
        Assert.Null(ImportReading.Parse(answer));

    [Fact]
    public void An_edited_payload_must_fit_its_kind()
    {
        Assert.NotNull(DraftPayloads.Normalize("company", JsonDocument.Parse("""{ "name": "Acme", "extra": 1 }""").RootElement));
        Assert.Null(DraftPayloads.Normalize("position", JsonDocument.Parse("""{ "startDate": "not a date" }""").RootElement));
    }
}
