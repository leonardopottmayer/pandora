namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>How the month's budgets are going: the total (OR-4) and one line per budgeted category.</summary>
public sealed record BudgetsDto(decimal Amount, decimal Spent, decimal Expected, IReadOnlyList<BudgetStatusDto> Items);

/// <param name="Expected">Where spending would be today at an even pace (OR-5).</param>
public sealed record BudgetStatusDto(
    Guid CategoryId, Guid? ParentCategoryId, DateOnly StartsOn, decimal Amount, decimal Spent, decimal Expected);
