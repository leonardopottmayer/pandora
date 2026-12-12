using System.Text.Json;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.SystemPacks;

/// <summary>
/// The system packs as the code declares them: one embedded JSON file per pack in <c>SystemPacks/</c>, with a fixed
/// <c>id</c> and a <c>revision</c> to raise whenever the file changes. An item's position is its place in the file.
/// </summary>
public static class SystemPackFiles
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<SystemPackFile> Load()
    {
        var assembly = typeof(SystemPackFiles).Assembly;
        var files = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith("system-packs/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(n =>
            {
                using var stream = assembly.GetManifestResourceStream(n)!;
                return JsonSerializer.Deserialize<SystemPackFile>(stream, Options)
                    ?? throw new InvalidOperationException($"The system pack {n} is empty.");
            })
            .ToList();

        // Two files with one id or key are a mistake in the code; better to fail loudly than sync half of them.
        if (files.GroupBy(f => f.Id).FirstOrDefault(g => g.Count() > 1) is { } sameId)
            throw new InvalidOperationException($"Two system packs share the id {sameId.Key}.");
        if (files.GroupBy(f => f.Key).FirstOrDefault(g => g.Count() > 1) is { } sameKey)
            throw new InvalidOperationException($"Two system packs share the key {sameKey.Key}.");
        return files;
    }
}

public sealed record SystemPackFile(
    Guid Id, string Key, string Name, string? Description, string Access, int Revision, IReadOnlyList<SystemPackFileItem> Items)
{
    public PackAccess PackAccess => PackAccess.FromValue(Access);

    public IReadOnlyList<PackItemSpec> Specs() =>
        [.. Items.Select((i, position) => new PackItemSpec(
            PackItemKind.FromValue(i.Kind), i.Key, i.Name, i.Tags ?? [], position, i.Data.GetRawText(), i.Category))];
}

public sealed record SystemPackFileItem(string Kind, string Key, string Name, string[]? Tags, JsonElement Data, string? Category = null);
