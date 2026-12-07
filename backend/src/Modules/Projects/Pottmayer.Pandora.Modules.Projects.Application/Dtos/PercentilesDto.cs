namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>Percentiles by nearest rank, and the average.</summary>
public sealed record PercentilesDto(decimal P50, decimal P85, decimal P95, decimal Average);
