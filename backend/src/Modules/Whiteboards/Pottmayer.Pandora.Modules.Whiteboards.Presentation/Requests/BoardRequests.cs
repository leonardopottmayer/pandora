using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Requests;

/// <param name="TemplateId">A built-in template's name or one of the user's template ids; an empty board when left out.</param>
public sealed record CreateBoardRequest(string Name, string? TemplateId = null);

/// <param name="Name">The template's name; the board's when left out.</param>
public sealed record SaveAsTemplateRequest(string? Name = null);

public sealed record RenameBoardRequest(string Name);

/// <param name="Version">The version the document was loaded at (or the last save answered).</param>
public sealed record SaveBoardContentRequest(JsonElement Document, int Version);

public sealed record BoardVersionNameRequest(string? Name);

public sealed record RestoreBoardVersionRequest(int ExpectedVersion);
