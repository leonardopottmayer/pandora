using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Agenda.Presentation.DI;
using Pottmayer.Pandora.Modules.Channels.Presentation.DI;
using Pottmayer.Pandora.Modules.Communications.Presentation.DI;
using Pottmayer.Pandora.Modules.Files.Presentation.DI;
using Pottmayer.Pandora.Modules.Finances.Presentation.DI;
using Pottmayer.Pandora.Modules.Goals.Presentation.DI;
using Pottmayer.Pandora.Modules.Study.Presentation.DI;
using Pottmayer.Pandora.Modules.Career.Presentation.DI;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Integrations.Presentation.DI;
using Pottmayer.Pandora.Modules.Notes.Presentation.DI;
using Pottmayer.Pandora.Modules.Projects.Presentation.DI;
using Pottmayer.Pandora.Modules.Radar.Presentation.DI;
using Pottmayer.Pandora.Modules.Whiteboards.Presentation.DI;
using Pottmayer.Tars.Ai.Mcp.DI;
using Pottmayer.Pandora.Host.RateLimiting;
using Pottmayer.Tars.Web.Http.RateLimiting.AspNetCore.DI;

namespace Pottmayer.Pandora.Host.Mcp;

/// <summary>
/// The MCP server (docs/architecture/en/mcp-server.md): agents reach the modules' tools at <c>/api/mcp</c>
/// with an API key, and see only the tools the key may use.
/// </summary>
internal static class McpRegistration
{
    private const string Path = "/api/mcp";

    // Sent with initialize, so every client starts with it; the details live in pandora_guide (GuideTools).
    private const string Instructions =
        "Pandora is the user's personal system: finances, agenda, notes, goals, study, career, radar (news and feeds), email, notifications. "
        + "Tools take ids, found with the list tools, never names. Before the first call read pandora_guide(\"overview\"); "
        + "before writing Notes page content read pandora_guide(\"notes-blocks\"), and before investment positions "
        + "pandora_guide(\"finances-investments\"). pandora_guide() lists every topic.";

    public static IServiceCollection AddPandoraMcp(this IServiceCollection services)
    {
        services.AddMcpServer(options =>
            {
                options.ServerInfo = new Implementation
                {
                    Name = "pandora",
                    Version = typeof(McpRegistration).Assembly
                        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0",
                };
                options.ServerInstructions = Instructions;
            })
            // One HTTP request per message: nothing to keep between requests, any instance answers.
            .WithHttpTransport(options => options.Stateless = true)
            .WithMessageFilters(filters => filters.AddIncomingFilter(NameTheOperation))
            .AddTarsMcpPermissions()
            .WithTools<GuideTools>()
            .AddAgendaMcpTools()
            .AddChannelsMcpTools()
            .AddCommunicationsMcpTools()
            .AddFilesMcpTools()
            .AddFinancesMcpTools()
            .AddGoalsMcpTools()
            .AddIntegrationsMcpTools()
            .AddNotesMcpTools()
            .AddProjectsMcpTools()
            .AddRadarMcpTools()
            .AddStudyMcpTools()
            .AddCareerMcpTools()
            .AddWhiteboardsMcpTools();
        return services;
    }

    public static WebApplication MapPandoraMcp(this WebApplication app)
    {
        // A key only: a browser session has no business here, and OAuth comes later (P6).
        app.MapMcp(Path)
            .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = DeviceAuthorization.Scheme })
            .RequireTarsRateLimit(RateLimitingRegistration.Mcp);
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
