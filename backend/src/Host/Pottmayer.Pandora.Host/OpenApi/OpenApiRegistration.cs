using Pottmayer.Tars.Web.Http.OpenApi.DI;
using Scalar.AspNetCore;

namespace Pottmayer.Pandora.Host.OpenApi;

/// <summary>
/// The API reference (docs/architecture/en/api-docs.md): the OpenAPI document of each version under
/// <c>/api/docs/openapi</c>, read by Scalar and Swagger UI, and the AsyncAPI document of the integration events at
/// <c>/api/docs/asyncapi.json</c>. Served anonymously in every environment.
/// </summary>
internal static class OpenApiRegistration
{
    private const string DocsPath = "/api/docs";
    private const string DocumentPattern = DocsPath + "/openapi/{documentName}.json";
    private const string Version = "v1";

    public static IServiceCollection AddPandoraOpenApi(this IServiceCollection services)
    {
        // The default filter keeps the operations whose API-versioning group is the document name.
        services.AddOpenApi(Version, options =>
        {
            options.CreateSchemaReferenceId = SchemaIds.Create;
            options.AddDocumentTransformer<PandoraDocumentTransformer>();
            options.AddOperationTransformer<PandoraOperationTransformer>();
            options.AddTarsEnvelopeErrors();
            options.AddTarsJsonSchemas();
        });

        return services;
    }

    public static WebApplication MapPandoraApiDocs(this WebApplication app)
    {
        app.MapOpenApi(DocumentPattern);

        app.MapScalarApiReference(DocsPath + "/scalar", options => options
            .WithTitle("Pandora API")
            .WithOpenApiRoutePattern(DocumentPattern));

        app.UseSwaggerUI(options =>
        {
            options.RoutePrefix = DocsPath.TrimStart('/') + "/swagger";
            options.DocumentTitle = "Pandora API";
            options.SwaggerEndpoint($"{DocsPath}/openapi/{Version}.json", $"Pandora API {Version.ToUpperInvariant()}");
        });

        app.MapGet(DocsPath, () => Results.Redirect(DocsPath + "/scalar/")).ExcludeFromDescription();

        // The integration events, built once: the types don't change while the process runs.
        var asyncApi = new Lazy<string>(() => AsyncApiDocument.Build(app.Services).ToJsonString());
        app.MapGet(DocsPath + "/asyncapi.json", () => Results.Text(asyncApi.Value, "application/json"))
            .ExcludeFromDescription();

        return app;
    }
}
