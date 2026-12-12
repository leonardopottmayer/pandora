using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// What a pack holds (wbd009). <see cref="Data"/> is the item itself as JSON: an icon's SVG, a shape's SVG with its
/// text area and connection points, or a template's document.
/// </summary>
public sealed partial class PackItem
{
    public const int KeyMaxLength = 100;
    public const int NameMaxLength = 100;

    /// <summary>The new-board gallery's categories, in the order it lists them.</summary>
    public static readonly string[] TemplateCategories = ["flows", "software", "cloud", "agile", "workshops", "research", "strategy", "presentations"];

    public Guid Id { get; private set; }
    public Guid PackId { get; private set; }
    public PackItemKind Kind { get; private set; } = PackItemKind.Icon;
    public string Key { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    /// <summary>Extra words the panel search matches.</summary>
    public string[] Tags { get; private set; } = [];

    /// <summary>A template's place in the new-board gallery, one of <see cref="TemplateCategories"/>; null for other items.</summary>
    public string? Category { get; private set; }

    public int Position { get; private set; }
    public string Data { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private PackItem() { }

    internal static PackItem Create(Guid packId, PackItemSpec spec, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(), PackId = packId, Kind = spec.Kind, Key = spec.Key, Name = spec.Name.Trim(),
        Tags = spec.Tags, Category = spec.Category, Position = spec.Position, Data = spec.Data, CreatedAt = now,
    };

    internal void Change(PackItemSpec spec, DateTimeOffset now)
    {
        var name = spec.Name.Trim();
        if (Name == name && Tags.SequenceEqual(spec.Tags) && Category == spec.Category && Position == spec.Position && Data == spec.Data) return;
        (Name, Tags, Category, Position, Data, UpdatedAt) = (name, spec.Tags, spec.Category, spec.Position, spec.Data, now);
    }

    internal static Error? Validate(PackItemSpec spec)
    {
        if (spec.Key is not { Length: > 0 and <= KeyMaxLength } || !KeyPattern().IsMatch(spec.Key))
            return PackErrors.InvalidItem($"the key \"{spec.Key}\" must be lowercase letters and digits, joined by single hyphens or dots");
        if (Names.Clean(spec.Name, NameMaxLength) is null)
            return PackErrors.InvalidItem($"{spec.Key} needs a name of 1 to 100 characters");
        if (spec.Category is { } category && (spec.Kind != PackItemKind.Template || !TemplateCategories.Contains(category)))
            return PackErrors.InvalidItem($"{spec.Key}: only a template has a category, one of {string.Join(", ", TemplateCategories)}");
        if (string.IsNullOrWhiteSpace(spec.Data))
            return PackErrors.InvalidItem($"{spec.Key} has no data");
        return null;
    }

    [GeneratedRegex("^[a-z0-9]+([.-][a-z0-9]+)*$")]
    private static partial Regex KeyPattern();
}

/// <summary>An item as the code or an upload declares it; the pack keeps it as a <see cref="PackItem"/>.</summary>
public sealed record PackItemSpec(PackItemKind Kind, string Key, string Name, string[] Tags, int Position, string Data, string? Category = null);
