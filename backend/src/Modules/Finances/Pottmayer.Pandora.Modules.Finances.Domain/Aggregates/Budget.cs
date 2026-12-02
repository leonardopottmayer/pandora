using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

/// <summary>
/// One validity period of a monthly budget (fin028): it holds from <see cref="StartsOn"/> until the next period of
/// the same category and currency. A null <see cref="Amount"/> ends the budget from that month on.
/// </summary>
public sealed class Budget : AggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DateOnly StartsOn { get; private set; }
    public decimal? Amount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Budget() { }

    public static Budget Create(Guid userId, Guid categoryId, string currency, DateOnly startsOn, decimal? amount, TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(), UserId = userId, CategoryId = categoryId, Currency = currency,
            StartsOn = new DateOnly(startsOn.Year, startsOn.Month, 1), Amount = amount, CreatedAt = timeProvider.GetUtcNow(),
        };

    public void Change(decimal? amount, TimeProvider timeProvider)
    {
        Amount = amount;
        UpdatedAt = timeProvider.GetUtcNow();
    }
}
