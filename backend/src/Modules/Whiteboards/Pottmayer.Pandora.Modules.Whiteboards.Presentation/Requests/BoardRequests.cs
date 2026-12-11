using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Requests;

public sealed record CreateBoardRequest(string Name);

public sealed record RenameBoardRequest(string Name);

/// <param name="Version">The version the document was loaded at, or the one the last save answered.</param>
public sealed record SaveBoardContentRequest(JsonElement Document, int Version);

public sealed record BoardVersionNameRequest(string? Name);

/// <param name="ExpectedVersion">The board version the caller last saw.</param>
public sealed record RestoreBoardVersionRequest(int ExpectedVersion);
