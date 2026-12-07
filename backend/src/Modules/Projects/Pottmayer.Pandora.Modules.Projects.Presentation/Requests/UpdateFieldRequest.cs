using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Config">The whole settings object; the type never changes.</param>
public sealed record UpdateFieldRequest(string Name, JsonElement Config);
