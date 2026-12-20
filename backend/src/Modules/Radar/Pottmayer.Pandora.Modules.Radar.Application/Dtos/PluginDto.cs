using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;

namespace Pottmayer.Pandora.Modules.Radar.Application.Dtos;

/// <summary>A plugin as the follow dialog sees it: what it can do and the fields of its form.</summary>
public sealed record PluginDto(string Key, string Output, bool CanFollow, bool CanSearch, IReadOnlyList<PluginField> Fields)
{
    public static PluginDto From(IRadarPlugin p) => new(p.Key, p.Output.ToString().ToLowerInvariant(), p.CanFollow, p.CanSearch, p.Fields);
}
