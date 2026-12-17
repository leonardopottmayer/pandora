using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Pottmayer.Tars.Web.Http.Idempotency.AspNetCore;

namespace Pottmayer.Pandora.Host.Idempotency;

/// <summary>
/// <c>Idempotency-Key</c> (Tars, IETF draft) on every signed-in <c>/api</c> <c>POST</c>, <c>PUT</c> and <c>PATCH</c>,
/// honoured when the client sends it: a retry with the same key gets the first answer back instead of running again.
/// Left out: anonymous actions (sign-in and the like, whose answers carry tokens) and Server-Sent Events, which the
/// middleware would buffer.
/// </summary>
internal static class IdempotencyRegistration
{
    private static readonly string[] Methods = ["POST", "PUT", "PATCH"];

    public static ControllerActionEndpointConventionBuilder WithPandoraIdempotency(this ControllerActionEndpointConventionBuilder controllers)
    {
        controllers.Add(endpoint =>
        {
            var metadata = endpoint.Metadata;
            if (endpoint is RouteEndpointBuilder { RoutePattern.RawText: { } route }
                && route.TrimStart('/').StartsWith("api/", StringComparison.OrdinalIgnoreCase)
                && metadata.OfType<IHttpMethodMetadata>().Any(m => m.HttpMethods.Any(Methods.Contains))
                && !metadata.OfType<IAllowAnonymous>().Any()
                && !metadata.OfType<IProducesResponseTypeMetadata>().Any(p => p.ContentTypes.Contains("text/event-stream"))
                && !metadata.OfType<IdempotentAttribute>().Any())
                metadata.Add(new IdempotentAttribute { Required = false });
        });
        return controllers;
    }
}
