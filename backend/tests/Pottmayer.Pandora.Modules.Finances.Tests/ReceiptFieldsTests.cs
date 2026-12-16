using Pottmayer.Pandora.Modules.Finances.Application.Commands.ReadReceipt;
using Xunit;

namespace Pottmayer.Pandora.Modules.Finances.Tests;

public sealed class ReceiptFieldsTests
{
    private static readonly DateOnly Today = new(2026, 12, 16);

    [Fact]
    public void Reads_every_field_even_inside_a_code_fence()
    {
        var fields = ReceiptFields.Parse("""
            ```json
            {"amount": 42.899, "currency": "brl", "date": "2026-12-15", "merchant": " Padaria X ", "cardLastFour": "1234"}
            ```
            """, Today);

        Assert.Equal(new ReceiptFields(42.90m, new DateOnly(2026, 12, 15), "BRL", "Padaria X", "1234"), fields);
    }

    [Fact]
    public void Unknown_or_malformed_optional_fields_become_null()
    {
        var fields = ReceiptFields.Parse(
            """{"amount": 10, "currency": "R$", "date": "2026-12-01", "merchant": null, "cardLastFour": "12 34"}""", Today);

        Assert.Equal(new ReceiptFields(10m, new DateOnly(2026, 12, 1), null, null, null), fields);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"amount": 0, "date": "2026-12-15"}""")]
    [InlineData("""{"amount": -5, "date": "2026-12-15"}""")]
    [InlineData("""{"amount": "12,50", "date": "2026-12-15"}""")]
    [InlineData("""{"amount": 12.5, "date": null}""")]
    [InlineData("""{"amount": 12.5, "date": "15/12/2026"}""")]
    [InlineData("""{"amount": 12.5, "date": "2026-12-19"}""")]
    public void Refuses_an_answer_without_a_positive_amount_and_a_plausible_date(string answer) =>
        Assert.Null(ReceiptFields.Parse(answer, Today));

    [Fact]
    public void Accepts_a_date_up_to_two_days_ahead() =>
        Assert.NotNull(ReceiptFields.Parse("""{"amount": 1, "date": "2026-12-18"}""", Today));
}
