using Pottmayer.Pandora.Modules.Projects.Domain.Querying;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="SavedQueryId">Give this, <paramref name="Query"/> or <paramref name="Text"/>: exactly one.</param>
/// <param name="Chart">pie, bar, stacked-bar, pivot or trend.</param>
/// <param name="Aggregate">count (default) or sum:&lt;number field&gt;.</param>
/// <param name="From">A trend's range; 30 days ending today by default.</param>
public sealed record QueryChartRequest(
    Guid? SavedQueryId, Query? Query, string? Text, string? Chart, string? GroupBy, string? SplitBy, string? Aggregate,
    DateOnly? From, DateOnly? To);
