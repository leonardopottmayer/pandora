using Pottmayer.Pandora.Modules.Projects.Domain.Querying;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A query's results.</summary>
/// <param name="Query">The query that ran (the parsed one when it came as text).</param>
/// <param name="Text">The query's filter and sort as text.</param>
/// <param name="Groups">Null without a group by.</param>
/// <param name="Total">Every row, before the cap.</param>
/// <param name="Truncated">More than 1000 rows: only the first 1000 come.</param>
public sealed record QueryResultDto(
    Query Query, string Text, IReadOnlyList<QueryColumnDto> Columns, IReadOnlyList<QueryRowDto> Rows,
    IReadOnlyList<QueryGroupDto>? Groups, int Total, bool Truncated);
