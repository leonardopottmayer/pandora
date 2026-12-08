namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A saved or given query as a chart.</summary>
/// <param name="Chart">pie, bar, stacked-bar, pivot or trend.</param>
/// <param name="Aggregate">count or sum:&lt;numeric field&gt;.</param>
/// <param name="Series">The points; empty for a trend.</param>
/// <param name="Flow">A trend's cumulative flow of the matching items; null for the other charts.</param>
public sealed record QueryChartDto(
    string Chart, string? GroupBy, string? SplitBy, string Aggregate, IReadOnlyList<QueryChartPointDto> Series, decimal Total, FlowDto? Flow);
