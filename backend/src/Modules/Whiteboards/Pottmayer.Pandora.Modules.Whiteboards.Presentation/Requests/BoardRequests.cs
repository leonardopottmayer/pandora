using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Requests;

/// <param name="TemplateId">One of the user's templates to copy; an empty board when left out.</param>
/// <param name="PackTemplate">Instead, a pack's template, as <c>er.database-model</c> (GET templates/packs lists them).</param>
public sealed record CreateBoardRequest(string Name, Guid? TemplateId = null, string? PackTemplate = null, Guid? FolderId = null);

/// <param name="FolderId">The folder to move to; null for the root.</param>
public sealed record MoveToFolderRequest(Guid? FolderId);

public sealed record CreateFolderRequest(string Name, Guid? ParentId = null);

/// <param name="ParentId">The folder to move into; null for the root.</param>
public sealed record MoveFolderRequest(Guid? ParentId);

public sealed record RenameBoardRequest(string Name);

/// <param name="Version">The version the document was loaded at, or the one the last save answered.</param>
public sealed record SaveBoardContentRequest(JsonElement Document, int Version);

public sealed record BoardVersionNameRequest(string? Name);

/// <param name="ExpectedVersion">The board version the caller last saw.</param>
public sealed record RestoreBoardVersionRequest(int ExpectedVersion);

/// <param name="Name">The template's name; the board's when left out.</param>
public sealed record SaveAsTemplateRequest(string? Name = null);

public sealed record RenameTemplateRequest(string Name);

/// <param name="Format">mermaid or drawio.</param>
/// <param name="Source">The Mermaid code or the .drawio file's text, up to 500 KB.</param>
public sealed record ImportDiagramRequest(string Format, string Source);
