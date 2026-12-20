namespace Pottmayer.Pandora.Modules.Radar.Application.Dtos;

/// <summary>What a pasted address resolves to, shown before the user follows it.</summary>
public sealed record ResolvedSourceDto(string Plugin, IReadOnlyDictionary<string, string> Config, string Name, string? IconUrl);
