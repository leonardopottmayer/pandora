namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="Updated">How many items changed; items that already had the values are skipped.</param>
public sealed record BulkEditResultDto(int Updated);
