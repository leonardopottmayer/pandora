using ModelContextProtocol.Server;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>
/// The process of a project as MCP tools: backlog levels, item types with their allowed parents, workflow states and
/// transitions. Reading the whole process is <c>projects_get_project</c>.
/// </summary>
[McpServerToolType]
public sealed class ProcessTools
{
    // J2 contract stub: the workflow agent adds the tools.
}
