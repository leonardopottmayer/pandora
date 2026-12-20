using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;
using Xunit;

namespace Pottmayer.Pandora.Modules.Radar.Tests;

public sealed class FeedHttpTests
{
    [Fact]
    public async Task A_feed_sent_gzipped_unasked_reads_as_xml()
    {
        // g1 answers gzip even without Accept-Encoding; a local server stands in for it.
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        using var server = new HttpListener();
        server.Prefixes.Add($"http://localhost:{port}/");
        server.Start();
        var serving = Task.Run(async () =>
        {
            var context = await server.GetContextAsync();
            context.Response.AddHeader("Content-Encoding", "gzip");
            await using (var gzip = new GZipStream(context.Response.OutputStream, CompressionLevel.Fastest))
                await gzip.WriteAsync(Encoding.UTF8.GetBytes("<rss version=\"2.0\"><channel><title>g1</title></channel></rss>"));
            context.Response.Close();
        });

        using var http = new HttpClient(FeedHttp.Handler());
        var body = await FeedHttp.GetStringAsync(http, $"http://localhost:{port}/rss/", CancellationToken.None);
        await serving;

        Assert.StartsWith("<rss", body);
    }
}
