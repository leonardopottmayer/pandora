using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Support;

/// <summary>
/// The API reference (docs/architecture/en/api-docs.md). Generating the document fails on the whole API
/// when two modules clash, and only a request for it shows that: the rest of the API keeps working.
/// </summary>
[Collection("Integration")]
public sealed class ApiDocsTests(PandoraWebApplicationFactory factory)
{
    private const string DocumentUrl = "/api/docs/openapi/v1.json";

    private readonly HttpClient _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    [Fact]
    public async Task The_document_and_both_screens_are_served_anonymously()
    {
        using var document = await GetDocumentAsync();
        Assert.Contains(Paths(document).Select(p => p.Name), path => path.Contains("agenda/preferences", StringComparison.Ordinal));

        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/docs/scalar/")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/docs/swagger/index.html")).StatusCode);

        var docs = await _client.GetAsync("/api/docs");
        Assert.Equal(HttpStatusCode.Redirect, docs.StatusCode);
        Assert.Equal("/api/docs/scalar/", docs.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Operations_list_the_schemes_that_reach_them()
    {
        using var document = await GetDocumentAsync();
        var schemes = document.RootElement.GetProperty("components").GetProperty("securitySchemes");
        Assert.Equal("http", schemes.GetProperty("Bearer").GetProperty("type").GetString());
        Assert.Equal("X-Api-Key", schemes.GetProperty("ApiKey").GetProperty("name").GetString());

        // A plain [Authorize]: a session or a key.
        Assert.Equal(["ApiKey", "Bearer"], Schemes(Operation(document, "get", "/api/v1/agenda/preferences")));
        // Session only: keys cannot manage keys.
        Assert.Equal(["Bearer"], Schemes(Operation(document, "get", "/api/v1/identity/api-keys")));
        // Anonymous.
        Assert.Empty(Schemes(Operation(document, "post", "/api/v1/identity/auth/signin")));
    }

    [Fact]
    public async Task Every_operation_has_a_unique_id_a_tag_and_the_error_responses()
    {
        using var document = await GetDocumentAsync();
        var operations = Paths(document)
            .SelectMany(path => path.Value.EnumerateObject().Where(o => o.Value.TryGetProperty("responses", out _)))
            .Select(o => o.Value)
            .ToList();
        Assert.NotEmpty(operations);

        var ids = operations.Select(o => o.GetProperty("operationId").GetString()).ToList();
        Assert.Empty(ids.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key));
        Assert.Contains("identity.apiKeys.list", ids);

        // One tag per module, not per controller.
        var tags = document.RootElement.GetProperty("tags").EnumerateArray().Select(t => t.GetProperty("name").GetString()).ToList();
        Assert.Contains("Identity", tags);
        Assert.DoesNotContain("ApiKeys", tags);

        Assert.All(operations, operation =>
        {
            Assert.Equal(1, operation.GetProperty("tags").GetArrayLength());
            var responses = operation.GetProperty("responses");
            Assert.True(responses.TryGetProperty("429", out _));
            Assert.True(responses.TryGetProperty("404", out _));
        });
    }

    private async Task<JsonDocument> GetDocumentAsync()
    {
        var response = await _client.GetAsync(DocumentUrl);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static IEnumerable<JsonProperty> Paths(JsonDocument document) =>
        document.RootElement.GetProperty("paths").EnumerateObject();

    private static JsonElement Operation(JsonDocument document, string method, string path) =>
        document.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method);

    private static string[] Schemes(JsonElement operation) =>
        operation.TryGetProperty("security", out var security)
            ? security.EnumerateArray().SelectMany(r => r.EnumerateObject().Select(s => s.Name)).Order().ToArray()
            : [];
}
