namespace Pottmayer.Pandora.Modules.Admin.Application.Dtos;

/// <summary>One flag as OpenFeature evaluated it: the value, why (<c>STATIC</c>, <c>DEFAULT</c>, <c>DISABLED</c>) and the variant.</summary>
public sealed record FlagEvaluationDto(string Key, bool Value, string? Reason, string? Variant);
