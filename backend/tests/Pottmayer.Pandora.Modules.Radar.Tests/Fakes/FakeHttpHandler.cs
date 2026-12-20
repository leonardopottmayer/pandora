using System.Net;

namespace Pottmayer.Pandora.Modules.Radar.Tests.Fakes;

/// <summary>Answers each URL with a recorded fixture, or 404; records the requests.</summary>
public sealed class FakeHttpHandler(Dictionary<string, string> fixturesByUrl) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        var url = request.RequestUri!.ToString();
        return Task.FromResult(fixturesByUrl.TryGetValue(url, out var fixture)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Fixture.Read(fixture)) }
            : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}

public static class Fixture
{
    public static string Read(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
}
