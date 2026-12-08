namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A cumulative flow: items per state category per day (removed items left out).</summary>
public sealed record FlowDto(DateOnly From, DateOnly To, IReadOnlyList<FlowDayDto> Days);
