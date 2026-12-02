namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>
/// What was spent in one category. <see cref="CategoryId"/> is null for entries without a category;
/// <see cref="HasChildren"/> says the amount includes subcategories the chart can open.
/// </summary>
public sealed record CategoryAmountDto(Guid? CategoryId, decimal Amount, bool HasChildren);
