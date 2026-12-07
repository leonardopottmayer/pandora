namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A group of the results: its value of the group-by field, how many items, and the sums of the numeric columns.</summary>
public sealed record QueryGroupDto(string? Value, int Count, IReadOnlyDictionary<string, decimal> Sums);
