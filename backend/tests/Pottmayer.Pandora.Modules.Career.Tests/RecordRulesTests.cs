using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Xunit;

namespace Pottmayer.Pandora.Modules.Career.Tests;

/// <summary>The rules each record checks on save.</summary>
public sealed class RecordRulesTests
{
    private static readonly TimeProvider Time = TimeProvider.System;
    private static readonly DateOnly Start = new(2022, 3, 1);

    [Theory]
    [InlineData("https://acme.example", true)]
    [InlineData("  ", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("acme.example", false)]
    public void A_company_website_is_an_http_address_or_nothing(string website, bool ok) =>
        Assert.Equal(ok, Company.Create(Guid.NewGuid(), new CompanyFields("Acme", website, null, null), Time).IsSuccess);

    [Fact]
    public void A_blank_optional_field_is_stored_as_null()
    {
        var company = Company.Create(Guid.NewGuid(), new CompanyFields("  Acme  ", "  ", " ", null), Time).Value!;
        Assert.Equal("Acme", company.Name);
        Assert.Null(company.Website);
        Assert.Null(company.Location);
    }

    [Theory]
    [InlineData("clt", "remote", 2022, true)]
    [InlineData("clt", null, 2023, true)]
    [InlineData("employee", null, 2023, false)]
    [InlineData("pj", "office", 2023, false)]
    [InlineData("pj", null, 2021, false)]
    public void A_position_needs_known_values_and_an_end_after_the_start(string type, string? mode, int endYear, bool ok) =>
        Assert.Equal(ok, Position.Create(Guid.NewGuid(), new PositionFields(
            Guid.NewGuid(), "Dev", type, mode, Start, new DateOnly(endYear, 12, 31), null, null), Time).IsSuccess);

    [Theory]
    [InlineData(1500, "brl", "monthly", true)]
    [InlineData(-1, "BRL", "monthly", false)]
    [InlineData(1500, "REAL", "monthly", false)]
    [InlineData(1500, "BRL", "weekly", false)]
    public void A_salary_has_a_positive_amount_a_currency_code_and_a_known_period(decimal amount, string currency, string period, bool ok)
    {
        var salary = Salary.Create(Guid.NewGuid(), Guid.NewGuid(), new SalaryFields(Start, amount, currency, period, null, null), Time);
        Assert.Equal(ok, salary.IsSuccess);
        if (ok) Assert.Equal("BRL", salary.Value!.Currency);
    }

    [Fact]
    public void A_log_entry_needs_text_and_a_known_kind()
    {
        Assert.True(LogEntry.Create(Guid.NewGuid(), new LogEntryFields(Start, "decision", "Picked Postgres", null, null), Time).IsSuccess);
        Assert.False(LogEntry.Create(Guid.NewGuid(), new LogEntryFields(Start, "decision", "  ", null, null), Time).IsSuccess);
        Assert.False(LogEntry.Create(Guid.NewGuid(), new LogEntryFields(Start, "idea", "x", null, null), Time).IsSuccess);
    }

    [Fact]
    public void A_profile_link_needs_a_label_and_an_http_address()
    {
        var profile = Profile.Empty(Guid.NewGuid(), Time);
        Assert.True(profile.Update(new ProfileFields("Ana", null, null, null, null,
            [new ProfileLink("GitHub", "https://github.com/ana")]), Time).IsSuccess);
        Assert.False(profile.Update(new ProfileFields("Ana", null, null, null, null,
            [new ProfileLink("", "https://github.com/ana")]), Time).IsSuccess);
        Assert.False(profile.Update(new ProfileFields("Ana", null, null, null, null,
            [new ProfileLink("Site", "ftp://ana.example")]), Time).IsSuccess);
    }
}
