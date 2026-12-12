using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// A pack of icons, shapes and templates (wbd008) and its items (wbd009). A system pack has no owner: it ships in the
/// code with a fixed id and is synced at startup when its <see cref="Revision"/> changes. A user pack was uploaded and
/// only its owner sees it. Boards name pack content by key (<c>lucide:monitor</c>).
/// </summary>
public sealed partial class Pack : AggregateRoot<Guid>
{
    public const int KeyMaxLength = 50;
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    public string Key { get; private set; } = string.Empty;

    /// <summary>Null for a system pack.</summary>
    public Guid? OwnerUserId { get; private set; }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public PackAccess Access { get; private set; } = PackAccess.Free;
    public int Revision { get; private set; }
    public PackStatus Status { get; private set; } = PackStatus.Active;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private readonly List<PackItem> _items = [];
    public IReadOnlyList<PackItem> Items => _items;

    public bool IsSystem => OwnerUserId is null;

    private Pack() { }

    /// <summary>A system pack as the code declares it, with its fixed id.</summary>
    public static Result<Pack> CreateSystem(
        Guid id, string key, string name, string? description, PackAccess access, int revision,
        IReadOnlyList<PackItemSpec> items, TimeProvider timeProvider) =>
        Build(id, key, ownerUserId: null, name, description, access, revision, items, timeProvider);

    /// <summary>A pack a user uploaded; free, since only its owner sees it.</summary>
    public static Result<Pack> CreateForUser(
        Guid ownerUserId, string key, string name, string? description, IReadOnlyList<PackItemSpec> items,
        TimeProvider timeProvider) =>
        Build(Guid.CreateVersion7(), key, ownerUserId, name, description, PackAccess.Free, 1, items, timeProvider);

    /// <summary>
    /// Brings the pack to what <paramref name="items"/> say, matching items by kind and key: new ones are added,
    /// changed ones updated in place (keeping their ids), missing ones removed. A retired pack comes back active.
    /// </summary>
    public Error? Sync(
        string name, string? description, PackAccess access, int revision, IReadOnlyList<PackItemSpec> items,
        TimeProvider timeProvider)
    {
        if (ValidateHeader(name, description, revision) is { } headerError) return headerError;
        if (ValidateItems(items) is { } itemsError) return itemsError;

        var now = timeProvider.GetUtcNow();
        (Name, Description, Access, Revision, Status, UpdatedAt) = (name.Trim(), Clean(description), access, revision, PackStatus.Active, now);

        var wanted = items.ToDictionary(i => (i.Kind, i.Key));
        _items.RemoveAll(i => !wanted.ContainsKey((i.Kind, i.Key)));
        var existing = _items.ToDictionary(i => (i.Kind, i.Key));
        foreach (var spec in items)
        {
            if (existing.TryGetValue((spec.Kind, spec.Key), out var item)) item.Change(spec, now);
            else _items.Add(PackItem.Create(Id, spec, now));
        }
        return null;
    }

    /// <summary>The pack takes no new items on boards; what is already drawn keeps showing.</summary>
    public void Retire(TimeProvider timeProvider)
    {
        Status = PackStatus.Retired;
        UpdatedAt = timeProvider.GetUtcNow();
    }

    public static bool IsValidKey(string? key) => key is { Length: > 0 and <= KeyMaxLength } && KeyPattern().IsMatch(key);

    private static Result<Pack> Build(
        Guid id, string key, Guid? ownerUserId, string name, string? description, PackAccess access, int revision,
        IReadOnlyList<PackItemSpec> items, TimeProvider timeProvider)
    {
        if (!IsValidKey(key)) return Result<Pack>.Failure([PackErrors.InvalidKey]);
        if (ValidateHeader(name, description, revision) is { } headerError) return Result<Pack>.Failure([headerError]);
        if (ValidateItems(items) is { } itemsError) return Result<Pack>.Failure([itemsError]);

        var now = timeProvider.GetUtcNow();
        var pack = new Pack
        {
            Id = id, Key = key, OwnerUserId = ownerUserId, Name = name.Trim(), Description = Clean(description),
            Access = access, Revision = revision, CreatedAt = now,
        };
        pack._items.AddRange(items.Select(spec => PackItem.Create(id, spec, now)));
        return Result<Pack>.Success(pack);
    }

    private static Error? ValidateHeader(string name, string? description, int revision) =>
        Names.Clean(name, NameMaxLength) is null || Clean(description)?.Length > DescriptionMaxLength || revision < 1
            ? PackErrors.InvalidPack
            : null;

    private static Error? ValidateItems(IReadOnlyList<PackItemSpec> items)
    {
        foreach (var spec in items)
            if (PackItem.Validate(spec) is { } error) return error;
        var duplicate = items.GroupBy(i => (i.Kind, i.Key)).FirstOrDefault(g => g.Count() > 1);
        return duplicate is null ? null : PackErrors.InvalidItem($"{duplicate.Key.Kind} {duplicate.Key.Key} appears twice");
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex KeyPattern();
}
