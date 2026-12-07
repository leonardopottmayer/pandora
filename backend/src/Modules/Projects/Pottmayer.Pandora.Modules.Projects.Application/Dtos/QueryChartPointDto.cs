namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>One point of a query chart: a group (and a split for stacked bars and pivots) and its value; null is "empty".</summary>
public sealed record QueryChartPointDto(string? Group, string? Split, decimal Value);
