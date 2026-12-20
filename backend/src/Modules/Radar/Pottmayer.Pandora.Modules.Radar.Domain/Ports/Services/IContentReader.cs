namespace Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;

/// <summary>The main text of a web page, for the quality step when the feed brought only an excerpt.</summary>
public interface IContentReader
{
    /// <summary>The page's readable text, or null when it is not HTML, too short, or cannot be read.</summary>
    Task<string?> ReadAsync(string url, CancellationToken ct = default);
}
