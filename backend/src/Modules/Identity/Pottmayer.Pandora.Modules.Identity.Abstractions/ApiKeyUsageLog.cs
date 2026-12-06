namespace Pottmayer.Pandora.Modules.Identity.Abstractions;

/// <summary>
/// The usage log of API keys writes one row per request, named by the route template. An endpoint whose
/// route says nothing (the MCP endpoint, where every call is <c>POST /api/mcp</c>) names the operation
/// itself: <code>http.Items[ApiKeyUsageLog.OperationItem] = "mcp goals_add_entry";</code>
/// </summary>
public static class ApiKeyUsageLog
{
    /// <summary>The <c>HttpContext.Items</c> key the log reads the operation from, before the route.</summary>
    public const string OperationItem = "Pandora.ApiKeyUsage.Operation";
}
