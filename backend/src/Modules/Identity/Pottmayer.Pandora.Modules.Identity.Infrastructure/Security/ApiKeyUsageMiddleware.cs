using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;

namespace Pottmayer.Pandora.Modules.Identity.Infrastructure.Security;

/// <summary>
/// Records every request made with an API key in the key's usage log, after the response is sent: the
/// client never waits for it, and a failure to record is logged, never surfaced. Sessions are not logged.
/// </summary>
internal sealed class ApiKeyUsageMiddleware(
    RequestDelegate next, IServiceScopeFactory scopes, TimeProvider timeProvider, ILogger<ApiKeyUsageMiddleware> logger)
{
    public Task InvokeAsync(HttpContext http)
    {
        if (!Guid.TryParse(http.User.FindFirstValue(ApiKeyClaims.KeyId), out var keyId)
            || !Guid.TryParse(http.User.FindFirstValue("sub"), out var userId))
            return next(http);

        var occurredAt = timeProvider.GetUtcNow();
        var started = timeProvider.GetTimestamp();
        http.Response.OnCompleted(() => RecordAsync(http, keyId, userId, occurredAt, started));
        return next(http);
    }

    private async Task RecordAsync(HttpContext http, Guid keyId, Guid userId, DateTimeOffset occurredAt, long started)
    {
        try
        {
            // The route template, so the log reads as what was done ("/api/v{version}/notes/pages/{id}"), not which id,
            // unless the endpoint named the operation (the MCP tool called).
            var operation = http.Items[ApiKeyUsageLog.OperationItem] as string
                ?? (http.GetEndpoint() is RouteEndpoint route ? "/" + route.RoutePattern.RawText : http.Request.Path.Value ?? "/");
            var durationMs = (int)timeProvider.GetElapsedTime(started).TotalMilliseconds;

            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ApiKeyUsageRecorder>().RecordAsync(
                keyId, userId, http.Request.Method, operation, http.Response.StatusCode, durationMs,
                http.Connection.RemoteIpAddress?.ToString(), http.Request.Headers.UserAgent.ToString(), occurredAt);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not record a request of API key {ApiKeyId}.", keyId);
        }
    }
}
