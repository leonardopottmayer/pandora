using System.Globalization;
using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.ReadReceipt;

/// <summary>What the AI read from a receipt; <see cref="Parse"/> turns its JSON answer into this, or null.</summary>
public sealed record ReceiptFields(decimal Amount, DateOnly OccurredOn, string? Currency, string? Merchant, string? CardLastFour)
{
    public const string Instruction = """
        You read a payment receipt, card slip or invoice (nota fiscal / cupom fiscal).
        Answer with JSON only, no prose and no code fence:
        {"amount": number, "currency": "ISO 4217 code", "date": "yyyy-MM-dd", "merchant": "store or payee name", "cardLastFour": "4 digits"}
        amount is the total paid, positive, with a dot for decimals. Use null for anything you cannot read.
        """;

    /// <summary>
    /// Null when the answer is not the expected JSON, the amount is not positive, the date is missing or
    /// more than two days after <paramref name="today"/>.
    /// </summary>
    public static ReceiptFields? Parse(string answer, DateOnly today)
    {
        var json = answer.Trim();
        var start = json.IndexOf('{');
        var end = json.LastIndexOf('}');
        if (start < 0 || end <= start) return null;

        try
        {
            using var doc = JsonDocument.Parse(json[start..(end + 1)]);
            var root = doc.RootElement;
            if (!root.TryGetProperty("amount", out var amountEl) || amountEl.ValueKind != JsonValueKind.Number
                || !amountEl.TryGetDecimal(out var amount) || amount <= 0)
                return null;
            if (Text(root, "date") is not { } dateText
                || !DateOnly.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                || date > today.AddDays(2))
                return null;

            var currency = Text(root, "currency")?.ToUpperInvariant();
            var lastFour = Text(root, "cardLastFour");
            return new ReceiptFields(
                decimal.Round(amount, 2),
                date,
                currency is { Length: 3 } && currency.All(char.IsAsciiLetter) ? currency : null,
                Text(root, "merchant") is { } merchant ? merchant[..Math.Min(merchant.Length, 200)] : null,
                lastFour is { Length: 4 } && lastFour.All(char.IsAsciiDigit) ? lastFour : null);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String && el.GetString()?.Trim() is { Length: > 0 } s
            ? s
            : null;
}
