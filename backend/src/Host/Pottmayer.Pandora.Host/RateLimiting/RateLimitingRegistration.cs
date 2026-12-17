using System.Security.Claims;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.Web.Http.RateLimiting.AspNetCore;
using Pottmayer.Tars.Web.Http.RateLimiting.AspNetCore.DI;
using Pottmayer.Tars.Web.Http.RateLimiting.AspNetCore.Options;

namespace Pottmayer.Pandora.Host.RateLimiting;

/// <summary>
/// Pandora's rate limits on the Tars rate limiter (fixed windows counted in the <c>ICacheStore</c>, today the
/// in-memory one: a restart resets them). An endpoint counts against one policy: its own <c>[TarsRateLimit]</c>
/// (<see cref="RateLimitPolicies"/>), <see cref="Mcp"/> for the MCP server, <see cref="Api"/> for every other
/// <c>/api</c> endpoint. Quotas come from <c>Pandora:RateLimiting:Policies</c>; the defaults are below.
/// </summary>
internal static class RateLimitingRegistration
{
    public const string SectionName = "Pandora:RateLimiting";

    /// <summary>Every <c>/api</c> endpoint without a policy of its own, per API key, user or IP.</summary>
    public const string Api = "api";

    /// <summary>The MCP server, per API key or user: agents call many tools in a burst.</summary>
    public const string Mcp = "mcp";

    public static IHostApplicationBuilder AddPandoraRateLimiting(this IHostApplicationBuilder builder)
    {
        builder.AddTarsRateLimitingOptions(SectionName, o =>
        {
            Declare(o, Api, quota: 300, KeyOrUser);
            Declare(o, Mcp, quota: 600, KeyOrUser);
            Declare(o, RateLimitPolicies.Auth, quota: 10, http => $"ip:{Ip(http)}");
            Declare(o, RateLimitPolicies.Assistant, quota: 20, KeyOrUser);
        });
        return builder;
    }

    /// <summary>Puts every <c>/api</c> controller action without a policy of its own under <see cref="Api"/>.</summary>
    public static ControllerActionEndpointConventionBuilder WithPandoraRateLimit(this ControllerActionEndpointConventionBuilder controllers)
    {
        controllers.Add(endpoint =>
        {
            if (endpoint is RouteEndpointBuilder { RoutePattern.RawText: { } route }
                && route.TrimStart('/').StartsWith("api/", StringComparison.OrdinalIgnoreCase)
                && !endpoint.Metadata.OfType<TarsRateLimitAttribute>().Any())
                endpoint.Metadata.Add(new TarsRateLimitAttribute(Api));
        });
        return controllers;
    }

    // Configuration may set only the quota or the window; the rest keeps the default.
    private static void Declare(RateLimitingOptions options, string name, int quota, Func<HttpContext, string> partition)
    {
        if (!options.Policies.TryGetValue(name, out var policy))
            options.Policies[name] = policy = new RateLimitPolicyOptions();
        if (policy.Quota == 0)
            policy.Quota = quota;
        if (policy.Window == 0)
            policy.Window = 60;
        policy.Partition = partition;
    }

    // An API key counts apart from its owner's session; the client IP is the one the forwarded headers resolved.
    private static string KeyOrUser(HttpContext http)
    {
        if (http.User.FindFirstValue(ApiKeyClaims.KeyId) is { } keyId)
            return $"key:{keyId}";
        var user = http.User.FindFirstValue("sub") ?? http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return user is null ? $"ip:{Ip(http)}" : $"user:{user}";
    }

    private static string Ip(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
