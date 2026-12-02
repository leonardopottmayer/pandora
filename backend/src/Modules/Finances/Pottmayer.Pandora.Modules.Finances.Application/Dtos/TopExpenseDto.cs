namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>One of the largest purchases in a period, with where it was made.</summary>
public sealed record TopExpenseDto(
    Guid Id, DateOnly OccurredOn, string Description, decimal Amount, Guid? CategoryId, Guid? AccountId, Guid? CardId);
