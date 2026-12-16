using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Finances.Application.Services;

/// <summary>
/// The quote the user picked for an asset: <c>none</c> turns quoting off; a source (<c>brapi</c>, <c>coingecko</c>,
/// <c>ptax</c>) needs a symbol. Not given (null) means the class default on create and no change on edit.
/// </summary>
internal static class AssetQuoteChoice
{
    public const string None = "none";

    /// <summary>False when the choice is invalid: an unknown source, or a source without a symbol.</summary>
    public static bool TryParse(string? source, string? symbol, out MarketSource? parsed)
    {
        parsed = null;
        if (source is null || source == None) return true;
        if (!MarketSource.IsSupported(source) || string.IsNullOrWhiteSpace(symbol)) return false;
        parsed = MarketSource.FromValue(source);
        return parsed.QuotesAssets;
    }
}
