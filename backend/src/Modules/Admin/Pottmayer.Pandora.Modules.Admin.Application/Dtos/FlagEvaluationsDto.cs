namespace Pottmayer.Pandora.Modules.Admin.Application.Dtos;

/// <summary>The OFREP bulk evaluation body: <c>{ "flags": [...] }</c>.</summary>
public sealed record FlagEvaluationsDto(IReadOnlyList<FlagEvaluationDto> Flags);
