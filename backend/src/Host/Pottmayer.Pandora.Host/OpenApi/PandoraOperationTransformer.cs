using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Pottmayer.Pandora.Modules.Identity.Abstractions;

namespace Pottmayer.Pandora.Host.OpenApi;

/// <summary>
/// Per operation: the module as tag, a stable operationId, the schemes that reach it and the rate
/// limiter's 429. The <c>HttpProblem</c> schema is registered by Tars' <c>AddTarsEnvelopeErrors()</c>.
/// </summary>
internal sealed class PandoraOperationTransformer : IOpenApiOperationTransformer
{
    private const string ModulesNamespace = "Pottmayer.Pandora.Modules.";
    private const string PlatformTag = "Platform";
    private static readonly string[] AllSchemes = [SessionAuthorization.Scheme, DeviceAuthorization.Scheme];

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken ct)
    {
        if (context.Description.ActionDescriptor is not ControllerActionDescriptor action)
            return Task.CompletedTask;

        var document = context.Document!;
        var tag = ModuleOf(action.ControllerTypeInfo) ?? PlatformTag;
        document.Tags ??= new HashSet<OpenApiTag>();
        if (!document.Tags.Any(t => t.Name == tag))
            document.Tags.Add(new OpenApiTag { Name = tag });
        operation.Tags = new HashSet<OpenApiTagReference> { new(tag, document) };

        operation.OperationId = string.Join('.',
            Camel(tag), Camel(action.ControllerName), Camel(TrimSuffix(action.MethodInfo.Name, "Async")));

        var metadata = action.EndpointMetadata;
        if (!metadata.OfType<IAllowAnonymous>().Any())
        {
            // A plain [Authorize] takes a session or a key; one naming its schemes takes only those.
            var named = metadata.OfType<IAuthorizeData>()
                .SelectMany(a => (a.AuthenticationSchemes ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                .Distinct()
                .ToArray();

            operation.Security = (named.Length > 0 ? named : AllSchemes)
                .Select(scheme => new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(scheme, document)] = [] })
                .ToList();
        }

        // Every /api request counts against a rate limit policy (RateLimitingRegistration).
        operation.Responses ??= [];
        operation.Responses.TryAdd("429", new OpenApiResponse
        {
            Description = "Too Many Requests",
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/problem+json"] = new() { Schema = new OpenApiSchemaReference("HttpProblem", document) },
            },
        });

        return Task.CompletedTask;
    }

    private static string? ModuleOf(Type controller) =>
        controller.Namespace is { } ns && ns.StartsWith(ModulesNamespace, StringComparison.Ordinal)
            ? ns[ModulesNamespace.Length..].Split('.')[0]
            : null;

    private static string TrimSuffix(string value, string suffix) =>
        value.EndsWith(suffix, StringComparison.Ordinal) ? value[..^suffix.Length] : value;

    private static string Camel(string value) => char.ToLowerInvariant(value[0]) + value[1..];
}
