using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Requests;

public sealed record CreateBoardRequest(string Name);

public sealed record RenameBoardRequest(string Name);

/// <param name="Version">The version the document was loaded at, or the one the last save answered.</param>
public sealed record SaveBoardContentRequest(JsonElement Document, int Version);
