using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

/// <summary>
/// How the user wants one chart card drawn (fin027): the chart type picked in its switcher and whether a
/// page's band of cards is collapsed. One per user and card key; the front falls back to the card's default
/// when the key or the view is one it no longer knows.
/// </summary>
public sealed class ChartView : AggregateRoot<Guid>
{
    public const int MaxCardKeyLength = 40;
    public const int MaxViewLength = 20;

    public Guid UserId { get; private set; }
    public string CardKey { get; private set; } = string.Empty;
    public string? View { get; private set; }
    public bool? Collapsed { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private ChartView() { }

    public static ChartView Create(Guid userId, string cardKey, TimeProvider timeProvider) =>
        new() { Id = Guid.CreateVersion7(), UserId = userId, CardKey = cardKey, UpdatedAt = timeProvider.GetUtcNow() };

    /// <summary>Applies what was sent; a null leaves that part as it was.</summary>
    public void Change(string? view, bool? collapsed, TimeProvider timeProvider)
    {
        if (view is not null) View = view;
        if (collapsed is not null) Collapsed = collapsed;
        UpdatedAt = timeProvider.GetUtcNow();
    }
}
