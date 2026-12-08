using Pottmayer.Pandora.Modules.Projects.Domain.Querying;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A query text read into its tree: the filter and the sort.</summary>
public sealed record ParsedQueryDto(Query Query);
