using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>How the user wants one chart card drawn; null parts fall back to the card's defaults.</summary>
public sealed record ChartViewDto(string CardKey, string? View, bool? Collapsed)
{
    public static ChartViewDto From(ChartView v) => new(v.CardKey, v.View, v.Collapsed);
}
