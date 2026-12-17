using System.Net;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Host;

/// <summary>The health endpoints answer anonymously, and readiness passes with the database up.</summary>
[Collection("Integration")]
public sealed class HealthTests(PandoraWebApplicationFactory factory)
{
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_endpoint_passes(string path)
    {
        var response = await factory.CreateClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/health+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"status\":\"pass\"", await response.Content.ReadAsStringAsync());
    }
}
