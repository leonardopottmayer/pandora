using System.Text.Json;
using ModelContextProtocol;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>Reads a query argument an agent sent as JSON; a malformed one fails the call like an invalid query.</summary>
internal static class QueryJson
{
    public static T? Read<T>(JsonElement json)
    {
        try
        {
            return json.Deserialize<T>(Query.Json);
        }
        catch (JsonException e)
        {
            throw new McpException($"Queries.Invalid: {e.Message}");
        }
    }
}
