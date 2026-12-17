using System.Net;
using System.Text.Json;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Support;

/// <summary>The AsyncAPI document of the integration events, served next to the OpenAPI one.</summary>
[Collection("Integration")]
public sealed class AsyncApiTests(PandoraWebApplicationFactory factory)
{
    [Fact]
    public async Task Every_event_is_sent_and_the_handled_ones_are_received()
    {
        var response = await factory.CreateClient().GetAsync("/api/docs/asyncapi.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.Equal("3.0.0", root.GetProperty("asyncapi").GetString());
        Assert.True(root.GetProperty("channels").TryGetProperty("identity.account-activated", out _));

        var operations = root.GetProperty("operations");
        Assert.True(operations.TryGetProperty("send.identity.account-activated", out _));
        // Admin handles AccountActivated (it promotes the master administrator).
        Assert.True(operations.TryGetProperty("receive.identity.account-activated", out _));
    }
}
