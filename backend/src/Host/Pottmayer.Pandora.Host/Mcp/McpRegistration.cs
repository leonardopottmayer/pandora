using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Agenda.Presentation.DI;
using Pottmayer.Pandora.Modules.Channels.Presentation.DI;
using Pottmayer.Pandora.Modules.Communications.Presentation.DI;
using Pottmayer.Pandora.Modules.Finances.Presentation.DI;
using Pottmayer.Pandora.Modules.Goals.Presentation.DI;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Integrations.Presentation.DI;
using Pottmayer.Pandora.Modules.Notes.Presentation.DI;
using Pottmayer.Pandora.Modules.Projects.Presentation.DI;
using Pottmayer.Tars.Ai.Mcp.DI;

namespace Pottmayer.Pandora.Host.Mcp;

/// <summary>
/// The MCP server (docs/architecture/en/mcp-server.md): agents reach the modules' tools at <c>/api/mcp</c>
/// with an API key, and see only the tools the key may use.
/// </summary>
internal static class McpRegistration
{
    private const string Path = "/api/mcp";

    public static IServiceCollection AddPandoraMcp(this IServiceCollection services)
    {
        services.AddMcpServer(options => options.ServerInfo = new Implementation
            {
                Name = "pandora",
                Version = typeof(McpRegistration).Assembly
                    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0",
            })
            // One HTTP request per message: nothing to keep between requests, any instance answers.
            .WithHttpTransport(options => options.Stateless = true)
            .WithMessageFilters(filters => filters.AddIncomingFilter(NameTheOperation))
            .AddTarsMcpPermissions()
            .AddAgendaMcpTools()
            .AddChannelsMcpTools()
            .AddCommunicationsMcpTools()
            .AddFinancesMcpTools()
            .AddGoalsMcpTools()
            .AddIntegrationsMcpTools()
            .AddNotesMcpTools()
            .AddProjectsMcpTools();
        return services;
    }

    public static WebApplication MapPandoraMcp(this WebApplication app)
    {
        // A key only: a browser session has no business here, and OAuth comes later (P6).
        app.MapMcp(Path).RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = DeviceAuthorization.Scheme });
        return app;
    }

    /// <summary>Every call is <c>POST /api/mcp</c>, so the key's usage log reads the tool called instead.</summary>
    private static McpMessageHandler NameTheOperation(McpMessageHandler next) => (context, ct) =>
    {
        var operation = context.JsonRpcMessage switch
        {
            JsonRpcRequest { Method: RequestMethods.ToolsCall } call => $"mcp {call.Params?["name"]}",
            JsonRpcRequest request => $"mcp {request.Method}",
            JsonRpcNotification notification => $"mcp {notification.Method}",
            _ => null,
        };
        if (operation is not null && context.Services?.GetService<IHttpContextAccessor>()?.HttpContext is { } http)
            http.Items[ApiKeyUsageLog.OperationItem] = operation;
        return next(context, ct);
    };
}
