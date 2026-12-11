using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Type">text, long-text, number, decimal, date, date-time, boolean, single-select, multi-select, url or user.</param>
/// <param name="Config">The type's settings, such as <c>{ "options": [{ "id", "label", "color" }] }</c> for a select.</param>
public sealed record CreateFieldRequest(string Name, string Type, JsonElement Config);
