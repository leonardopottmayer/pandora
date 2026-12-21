using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Application.Services;

/// <summary>Resolves the follow form through its plugin, guessing the plugin from the first value when none is given.</summary>
public sealed class SourceResolver(RadarPlugins plugins)
{
    public async Task<Result<ResolvedSourceDto>> ResolveAsync(string? pluginKey, IReadOnlyDictionary<string, string> values, CancellationToken ct)
    {
        var plugin = pluginKey is { Length: > 0 }
            ? plugins.Find(pluginKey)
            : values.Values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) is { } pasted ? plugins.Guess(pasted) : null;
        if (plugin is null || !plugin.CanFollow) return Result<ResolvedSourceDto>.Failure([RadarErrors.PluginNotFound]);

        // A pasted text (a guessed plugin, or an agent sending just an address) goes in the plugin's first field.
        var input = plugin.Fields.Any(f => values.ContainsKey(f.Key))
            ? values
            : new Dictionary<string, string> { [plugin.Fields[0].Key] = values.Values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? string.Empty };
        try
        {
            var resolved = await plugin.ResolveAsync(input, ct);
            return resolved.IsFailure
                ? Result<ResolvedSourceDto>.Failure([.. resolved.Errors])
                : Result<ResolvedSourceDto>.Success(new ResolvedSourceDto(plugin.Key, resolved.Value!.Config, resolved.Value.Name, resolved.Value.IconUrl));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Xml.XmlException or FormatException)
        {
            return Result<ResolvedSourceDto>.Failure([RadarErrors.CannotResolve]);
        }
    }
}
