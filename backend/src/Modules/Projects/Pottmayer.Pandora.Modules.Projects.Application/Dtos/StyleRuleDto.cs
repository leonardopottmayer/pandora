using Pottmayer.Pandora.Modules.Projects.Domain.Querying;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A board's style rule: cards matching <paramref name="Filter"/> take <paramref name="Color"/> (#RRGGBB).</summary>
public sealed record StyleRuleDto(QueryNode Filter, string Color);
