using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Files.Domain.Entities;

/// <summary>
/// A folder of the library (fil007): a name in a tree, nothing on disk. <see cref="Module"/> marks the
/// folder a module's uploads land in; once created it is an ordinary folder the user can rename or move.
/// Deleting a folder moves what it holds up a level first.
/// </summary>
public sealed class LibraryFolder : IAuditable
{
    public const int NameMaxLength = 100;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>One of <c>LibraryModules</c> for a module folder, null otherwise.</summary>
    public string? Module { get; private set; }

    public Guid? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    private LibraryFolder() { }

    public static bool IsValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= NameMaxLength;

    public static LibraryFolder Create(Guid userId, Guid? parentId, string name, string? module = null) =>
        new() { Id = Guid.CreateVersion7(), UserId = userId, ParentId = parentId, Name = name.Trim(), Module = module };

    public void Rename(string name) => Name = name.Trim();

    public void MoveTo(Guid? parentId) => ParentId = parentId == Id ? null : parentId;

    /// <summary>
    /// True when moving <paramref name="folderId"/> under <paramref name="newParentId"/> would put it inside
    /// itself: walking up from the new parent reaches the folder.
    /// </summary>
    public static bool WouldCreateCycle(Guid folderId, Guid? newParentId, IReadOnlyDictionary<Guid, Guid?> parents)
    {
        for (var current = newParentId; current is { } id; current = parents.GetValueOrDefault(id))
            if (id == folderId)
                return true;
        return false;
    }
}
