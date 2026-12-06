using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Pottmayer.Pandora.Modules.Identity.Abstractions;

namespace Pottmayer.Pandora.Host.OpenApi;

/// <summary>The document's title and the two ways to authenticate: a session or an API key.</summary>
internal sealed class PandoraDocumentTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        document.Info.Title = "Pandora API";

        // The generator writes the request's host, which a proxy may pass without its port (nginx in
        // staging). With no servers, Scalar and Swagger UI call the origin they are served from.
        document.Servers = [];

        // The generator lists one tag per controller; operations carry their module's (PandoraOperationTransformer).
        var used = document.Paths.Values
            .SelectMany(path => path.Operations?.Values.AsEnumerable() ?? [])
            .SelectMany(operation => operation.Tags?.AsEnumerable() ?? [])
            .Select(tag => tag.Name)
            .ToHashSet();
        foreach (var unused in document.Tags?.Where(tag => !used.Contains(tag.Name!)).ToList() ?? [])
            document.Tags!.Remove(unused);

        document.AddComponent<IOpenApiSecurityScheme>(SessionAuthorization.Scheme, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "The browser session's access token.",
        });
        document.AddComponent<IOpenApiSecurityScheme>(DeviceAuthorization.Scheme, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = "X-Api-Key",
            Description = "An API key, created in Account › API keys.",
        });

        return Task.CompletedTask;
    }
}
