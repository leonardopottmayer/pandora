namespace Pottmayer.Pandora.Modules.Files.Presentation.Requests;

/// <summary>Null fields stay as they are. <paramref name="FolderId"/> moves the file; <paramref name="ToRoot"/> moves it to the root.</summary>
public sealed record ChangeLibraryFileRequest(string? Name, Guid? FolderId, bool ToRoot, IReadOnlyList<Guid>? TagIds);

/// <param name="ParentId">Null: at the top.</param>
public sealed record CreateLibraryFolderRequest(string Name, Guid? ParentId);

/// <summary>Renames when <paramref name="Name"/> is set; otherwise moves under <paramref name="ParentId"/> (null: to the top).</summary>
public sealed record ChangeLibraryFolderRequest(string? Name, Guid? ParentId);

public sealed record SaveTagRequest(string Name, string? Color);
