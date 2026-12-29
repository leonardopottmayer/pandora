namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>
/// What a collection's transactions in one currency add up to, counted like the charts: posted income,
/// purchases and refunds. <see cref="Categories"/> splits the spending by top-level category.
/// </summary>
public sealed record CollectionTotalDto(
    string Currency, decimal Spent, decimal Earned, decimal Balance, IReadOnlyList<CategoryAmountDto> Categories);
