using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>Conditional GETs (§3.3): the ETag and Last-Modified of the last answer travel in the source's fetch state.</summary>
internal static class FeedHttp
{
    /// <summary>Feeds and pages above this are not read.</summary>
    public const int MaxBytes = 5 * 1024 * 1024;

    public const string UserAgent = "Mozilla/5.0 (compatible; PandoraRadar/1.0; personal feed reader)";

    private sealed record State(string? ETag, string? LastModified);

    /// <summary>The body and the new state, or a null body when the server says nothing changed (304).</summary>
    public static async Task<(string? Body, string? State)> GetAsync(HttpClient http, string url, string? state, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        var previous = state is null ? null : JsonSerializer.Deserialize<State>(state);
        if (previous?.ETag is { } etag && EntityTagHeaderValue.TryParse(etag, out var tag)) request.Headers.IfNoneMatch.Add(tag);
        if (previous?.LastModified is { } modified && DateTimeOffset.TryParse(modified, out var since)) request.Headers.IfModifiedSince = since;

        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode == HttpStatusCode.NotModified) return (null, state);
        response.EnsureSuccessStatusCode();

        var body = await ReadCappedAsync(response, ct);
        var next = new State(response.Headers.ETag?.ToString(), response.Content.Headers.LastModified?.ToString("R"));
        return (body, next.ETag is null && next.LastModified is null ? null : JsonSerializer.Serialize(next));
    }

    public static async Task<string> GetStringAsync(HttpClient http, string url, CancellationToken ct)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        return await ReadCappedAsync(response, ct);
    }

    /// <summary>A feed's XML without DTDs, so a hostile feed cannot expand entities.</summary>
    public static XDocument ParseXml(string body)
    {
        using var reader = XmlReader.Create(new StringReader(body.TrimStart('\uFEFF', ' ', '\r', '\n', '\t')),
            new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null });
        return XDocument.Load(reader);
    }

    /// <summary>Some sites (g1) answer gzip even when not asked; without decompression the body reads as binary, not a feed.</summary>
    public static HttpMessageHandler Handler() => new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All };

    public static void Configure(HttpClient http)
    {
        http.Timeout = TimeSpan.FromSeconds(20);
        http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        http.DefaultRequestHeaders.AcceptLanguage.ParseAdd("pt-BR,pt;q=0.9,en;q=0.8");
    }

    public static async Task<string> ReadCappedAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength > MaxBytes) throw new HttpRequestException("The response is too large.");
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var copy = new MemoryStream();
        var buffer = new byte[81920];
        int n;
        while ((n = await stream.ReadAsync(buffer, ct)) > 0)
        {
            if (copy.Length + n > MaxBytes) throw new HttpRequestException("The response is too large.");
            copy.Write(buffer, 0, n);
        }
        var charset = response.Content.Headers.ContentType?.CharSet?.Trim('"');
        var encoding = charset is null ? System.Text.Encoding.UTF8 : TryEncoding(charset);
        return encoding.GetString(copy.GetBuffer(), 0, (int)copy.Length);
    }

    private static System.Text.Encoding TryEncoding(string name)
    {
        try { return System.Text.Encoding.GetEncoding(name); }
        catch (ArgumentException) { return System.Text.Encoding.UTF8; }
    }
}
